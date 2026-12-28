using System;
using System.Linq;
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
/// Background CR outbox: every 10 seconds retries Pending/Failed targets (never blocks UI).
/// </summary>
public sealed class GroupCrOutboxWorker : IAsyncDisposable
{
    public static readonly TimeSpan RetryPeriod = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(30);
    private const int MaxTargetsPerTick = 16;

    private readonly GroupRepository _repo;
    private readonly MessengerServerManager _servers;
    private readonly AuthService _auth;
    private readonly SqliteGroupService? _groups;
    private readonly ILogger _logger;
    private readonly SemaphoreSlim _tickGate = new(1, 1);
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public GroupCrOutboxWorker(
        GroupRepository repo,
        MessengerServerManager servers,
        AuthService auth,
        IGroupService? groups = null,
        ILogger<GroupCrOutboxWorker>? logger = null)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _servers = servers ?? throw new ArgumentNullException(nameof(servers));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _groups = groups as SqliteGroupService;
        _logger = logger ?? NullLogger<GroupCrOutboxWorker>.Instance;
    }

    public void Start()
    {
        if (_loop != null)
            return;
        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => RunAsync(_cts.Token));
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

        _cts.Dispose();
        _cts = null;
        _loop = null;
        _tickGate.Dispose();
    }

    private async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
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
                _logger.LogWarning(ex, "Group CR outbox tick failed");
            }

            try
            {
                await Task.Delay(RetryPeriod, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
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

            var due = await _repo.ListDueOutboxTargetsAsync(MaxTargetsPerTick, ct).ConfigureAwait(false);
            foreach (var (outbox, target) in due)
            {
                ct.ThrowIfCancellationRequested();
                if (outbox.UserId != user.Id)
                    continue;
                if (!string.Equals(target.TargetKind, GroupCrOutboxTargetKind.MessengerServer,
                        StringComparison.Ordinal))
                {
                    // Peer kinds are filtered in ListDueOutboxTargetsAsync; keep as defense in depth.
                    continue;
                }

                await TrySendToMessengerServerAsync(user.NetworkIdShort, outbox, target, ct)
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            _tickGate.Release();
        }
    }

    private async Task TrySendToMessengerServerAsync(
        string srcNetworkId,
        GroupCrOutboxEntity outbox,
        GroupCrOutboxTargetEntity target,
        CancellationToken ct)
    {
        var nextRetry = DateTime.UtcNow.Add(RetryPeriod).Ticks;
        try
        {
            var servers = await _servers.ListAsync(ct).ConfigureAwait(false);
            var entity = servers.FirstOrDefault(s =>
                string.Equals(
                    GroupRepository.MessengerServerTargetKey(s.BaseUrl, s.FingerprintSha256),
                    target.TargetKey,
                    StringComparison.OrdinalIgnoreCase));
            if (entity == null || !MessengerServerManager.AllowsTraffic(entity))
            {
                await _repo.MarkOutboxTargetAsync(
                        target.Id,
                        GroupCrOutboxTargetStatus.Failed,
                        "Messenger server not available",
                        nextRetry,
                        ct)
                    .ConfigureAwait(false);
                NotifySyncStatus(outbox.GroupId);
                return;
            }

            var conn = await _servers.EnsureReadyAsync(entity, ct).ConfigureAwait(false);
            if (conn == null || !_servers.AllowsTraffic(conn))
            {
                await _repo.MarkOutboxTargetAsync(
                        target.Id,
                        GroupCrOutboxTargetStatus.Failed,
                        "Messenger server not ready",
                        nextRetry,
                        ct)
                    .ConfigureAwait(false);
                NotifySyncStatus(outbox.GroupId);
                return;
            }

            var now = DateTime.UtcNow;
            var dto = new MessageDto
            {
                MessageId = outbox.CrId,
                SrcNetworkId = srcNetworkId.Trim(),
                // Self-target: store-and-forward for other devices of the same NetworkId.
                TgtNetworkId = srcNetworkId.Trim(),
                CreatedUtc = now,
                UpdatedUtc = now,
                EncryptedDataBase64 = Convert.ToBase64String(outbox.PayloadBlob ?? []),
                // 0 = State, 1 = Ephemeral (server RetentionClass).
                RetentionClass = outbox.RetentionClass == 1 ? (byte)1 : (byte)0,
                GroupId = outbox.GroupId
            };

            using var sendCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            sendCts.CancelAfter(SendTimeout);
            await conn.Api.SendMessageAsync(dto, sendCts.Token).ConfigureAwait(false);

            await _repo.MarkOutboxTargetAsync(
                    target.Id,
                    GroupCrOutboxTargetStatus.Sent,
                    null,
                    DateTime.UtcNow.Ticks,
                    ct)
                .ConfigureAwait(false);
            NotifySyncStatus(outbox.GroupId);
            _logger.LogDebug(
                "Group CR {CrId} delivered to {TargetKey}",
                outbox.CrId, target.TargetKey);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogDebug(ex, "Group CR {CrId} send failed for {TargetKey}", outbox.CrId, target.TargetKey);
            await _repo.MarkOutboxTargetAsync(
                    target.Id,
                    GroupCrOutboxTargetStatus.Failed,
                    ex.Message,
                    nextRetry,
                    ct)
                .ConfigureAwait(false);
            NotifySyncStatus(outbox.GroupId);
        }
    }

    private void NotifySyncStatus(string groupIdKey)
    {
        if (_groups == null || !GroupRepository.TryParseGroupId(groupIdKey, out var groupId))
            return;
        _groups.RaiseSyncStatusChanged(groupId);
    }
}
