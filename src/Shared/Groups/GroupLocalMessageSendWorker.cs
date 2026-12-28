using System;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using ShortP2P.MessengerServer.Contracts.Dtos;

namespace TorgLink.Groups;

/// <summary>
/// Retries pending outgoing group messages every 30s, up to 5 attempts, then marks Failed.
/// Success = accepted by a messenger server that hosts group traffic (store-and-forward).
/// </summary>
public sealed class GroupLocalMessageSendWorker : IAsyncDisposable
{
    public static readonly TimeSpan RetryPeriod = SqliteGroupService.SendRetryInterval;
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);
    private const int MaxMessagesPerTick = 16;

    private readonly GroupRepository _repo;
    private readonly MessengerServerManager _servers;
    private readonly AuthService _auth;
    private readonly SqliteGroupService _groups;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _tickGate = new(1, 1);
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public GroupLocalMessageSendWorker(
        GroupRepository repo,
        MessengerServerManager servers,
        AuthService auth,
        IGroupService groups,
        ILogger<GroupLocalMessageSendWorker>? logger = null)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _servers = servers ?? throw new ArgumentNullException(nameof(servers));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _groups = groups as SqliteGroupService
                  ?? throw new ArgumentException("GroupLocalMessageSendWorker requires SqliteGroupService.",
                      nameof(groups));
        _logger = logger ?? NullLogger<GroupLocalMessageSendWorker>.Instance;
    }

    public void Start()
    {
        if (_loop != null)
            return;
        _cts = new CancellationTokenSource();
        _groups.LocalMessagesChanged += OnLocalMessagesChanged;
        _loop = Task.Run(() => RunAsync(_cts.Token));
    }

    private void OnLocalMessagesChanged(Guid groupId)
    {
        _ = groupId;
        var ct = _cts?.Token ?? CancellationToken.None;
        Task.Run(async () =>
        {
            try
            {
                await TickAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                // best-effort kick
            }
        }, ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_cts == null)
            return;
        try
        {
            _cts.Cancel();
        }
        catch
        {
            // ignore
        }

        if (_loop != null)
        {
            try
            {
                await _loop.ConfigureAwait(false);
            }
            catch
            {
                // ignore
            }
        }

        try
        {
            _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
        }
        catch
        {
            // ignore
        }

        _cts.Dispose();
        _cts = null;
        _loop = null;
        _tickGate.Dispose();
    }

    private async Task RunAsync(CancellationToken ct)
    {
        // Immediate first pass so new Pending rows are not stuck for a full interval.
        try
        {
            await TickAsync(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Group local message send initial tick failed");
        }

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(RetryPeriod, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await TickAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Group local message send tick failed");
            }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        if (!await _tickGate.WaitAsync(0, ct).ConfigureAwait(false))
            return;
        try
        {
            var user = _auth.CurrentUser;
            if (user == null)
                return;

            var due = await _repo.ListDueOutgoingLocalMessagesAsync(user.Id, MaxMessagesPerTick, ct)
                .ConfigureAwait(false);
            foreach (var row in due)
            {
                ct.ThrowIfCancellationRequested();
                await TrySendAsync(user.NetworkIdShort, row, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            _tickGate.Release();
        }
    }

    private async Task TrySendAsync(string srcNetworkId, GroupLocalMessageEntity row, CancellationToken ct)
    {
        var current = await _repo.GetLocalMessageAsync(row.UserId, row.MessageId, ct).ConfigureAwait(false);
        if (current == null ||
            await _repo.IsMessageDeletedAsync(row.UserId, row.GroupId, row.MessageId, ct).ConfigureAwait(false))
            return;

        var now = DateTime.UtcNow;
        row.AttemptCount += 1;
        row.LastAttemptUtcTicks = now.Ticks;

        try
        {
            var ok = await TryDepositOnMessengerServerAsync(srcNetworkId, row, ct).ConfigureAwait(false);
            if (ok)
            {
                row.DeliveryStatus = (int)GroupAggregateDeliveryStatus.Delivered;
                row.LastError = null;
                row.NextAttemptUtcTicks = now.Ticks;
                await _repo.UpsertLocalMessageAsync(row, ct).ConfigureAwait(false);
                NotifyChanged(row.GroupId);
                return;
            }

            row.LastError = "No messenger server accepted the group message.";
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            row.LastError = ex.Message;
            _logger.LogDebug(ex, "Group message {MessageId} send attempt failed", row.MessageId);
        }

        if (row.AttemptCount >= SqliteGroupService.MaxSendAttempts)
        {
            row.DeliveryStatus = (int)GroupAggregateDeliveryStatus.Failed;
            row.NextAttemptUtcTicks = now.Ticks;
        }
        else
        {
            row.DeliveryStatus = (int)GroupAggregateDeliveryStatus.Pending;
            row.NextAttemptUtcTicks = now.Add(RetryPeriod).Ticks;
        }

        await _repo.UpsertLocalMessageAsync(row, ct).ConfigureAwait(false);
        NotifyChanged(row.GroupId);
    }

    private async Task<bool> TryDepositOnMessengerServerAsync(
        string srcNetworkId,
        GroupLocalMessageEntity row,
        CancellationToken ct)
    {
        var user = _auth.CurrentUser;
        if (user == null)
            return false;
        var members = await _repo.ListMembersAsync(user.Id, row.GroupId, ct).ConfigureAwait(false);
        var targetNetworkIds = members
            .Where(m => m.Status == (int)GroupMemberStatus.Active)
            .Select(m => m.NetworkId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (targetNetworkIds.Length == 0)
            return false;

        var servers = await _servers.ListAsync(ct).ConfigureAwait(false);
        foreach (var entity in servers)
        {
            if (!MessengerServerManager.AllowsTraffic(entity))
                continue;

            var conn = await _servers.EnsureReadyAsync(entity, ct).ConfigureAwait(false);
            if (conn == null || !_servers.AllowsTraffic(conn))
                continue;

            var now = DateTime.UtcNow;
            if (!GroupRepository.TryParseGroupId(row.GroupId, out var groupGuid) ||
                !Guid.TryParseExact(row.MessageId, "N", out var subjectId))
                return false;
            var body = BuildPayload(row);
            var payload = GroupSignedEnvelopeCodec.Encode(
                GroupSignedEnvelopeCodec.KindMessage,
                groupGuid,
                subjectId,
                srcNetworkId,
                body,
                _auth.GetCurrentPrivateKey(),
                now);
            var dto = new MessageDto
            {
                MessageId = row.MessageId,
                SrcNetworkId = srcNetworkId.Trim(),
                TgtNetworkIds = targetNetworkIds,
                CreatedUtc = now,
                UpdatedUtc = now,
                EncryptedDataBase64 = Convert.ToBase64String(payload),
                RetentionClass = 1,
                GroupId = row.GroupId
            };

            using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            sendCts.CancelAfter(SendTimeout);
            await conn.Api.SendMessageAsync(dto, sendCts.Token).ConfigureAwait(false);
            return true;
        }

        return false;
    }

    private static byte[] BuildPayload(GroupLocalMessageEntity row)
    {
        // Compact local envelope until GroupSession/MSG codec lands.
        var header = Encoding.UTF8.GetBytes(
            "GLMSG|" + row.GroupId + "|" + row.Kind + "|" + (row.FileName ?? "") + "|");
        var body = row.PayloadBlob ?? Encoding.UTF8.GetBytes(row.Text ?? "");
        var combined = new byte[header.Length + body.Length];
        Buffer.BlockCopy(header, 0, combined, 0, header.Length);
        Buffer.BlockCopy(body, 0, combined, header.Length, body.Length);
        return combined;
    }

    private void NotifyChanged(string groupIdKey)
    {
        if (!GroupRepository.TryParseGroupId(groupIdKey, out var groupId))
            return;
        _groups.RaiseLocalMessagesChanged(groupId);
    }
}
