using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using ShortP2P.MessengerServer.Contracts;
using ShortP2P.MessengerServer.Contracts.Dtos;

namespace TorgLink.Groups;

/// <summary>Opens quorum sessions, submits encrypted votes, upserts admission (TRL-102).</summary>
public sealed class GroupQuorumClient
{
    private readonly MessengerServerManager _servers;

    public GroupQuorumClient(MessengerServerManager servers)
    {
        _servers = servers ?? throw new ArgumentNullException(nameof(servers));
    }

    public async Task UpsertAdmissionAsync(
        string groupId,
        string networkId,
        GroupAdmissionStatusDto status,
        string? role,
        CancellationToken ct = default)
    {
        var request = new UpsertGroupAdmissionRequest
        {
            GroupId = groupId,
            NetworkId = networkId,
            Status = status,
            Role = role
        };
        foreach (var conn in await ReadyConnectionsAsync(ct).ConfigureAwait(false))
        {
            try
            {
                await conn.Api.UpsertGroupAdmissionAsync(request, ct).ConfigureAwait(false);
            }
            catch
            {
                // Best-effort across known servers.
            }
        }
    }

    public async Task OpenApproveMemberQuorumAsync(
        string groupId,
        string crId,
        string initiatorNetworkId,
        string targetNetworkId,
        IReadOnlyList<string> eligibleVotersExcludingInitiator,
        CancellationToken ct = default)
    {
        var request = new OpenGroupQuorumRequest
        {
            GroupId = groupId,
            CrId = crId,
            InitiatorNetworkId = initiatorNetworkId,
            TargetNetworkId = targetNetworkId,
            ChangeType = "ApproveMember",
            EligibleVoterNetworkIds = eligibleVotersExcludingInitiator.ToArray(),
            CreatedUtc = DateTime.UtcNow
        };
        await OpenQuorumAsync(request, ct).ConfigureAwait(false);
    }

    public async Task OpenDeleteMessageQuorumAsync(
        string groupId,
        string crId,
        string initiatorNetworkId,
        IReadOnlyList<string> eligibleVotersExcludingInitiator,
        CancellationToken ct = default)
    {
        var request = new OpenGroupQuorumRequest
        {
            GroupId = groupId,
            CrId = crId,
            InitiatorNetworkId = initiatorNetworkId,
            ChangeType = "DeleteMessage",
            EligibleVoterNetworkIds = eligibleVotersExcludingInitiator.ToArray(),
            CreatedUtc = DateTime.UtcNow
        };
        await OpenQuorumAsync(request, ct).ConfigureAwait(false);
    }

    public async Task OpenCrQuorumAsync(
        string groupId,
        string crId,
        string initiatorNetworkId,
        string changeType,
        string? targetNetworkId,
        IReadOnlyList<string> eligibleVotersExcludingInitiator,
        CancellationToken ct = default)
    {
        var request = new OpenGroupQuorumRequest
        {
            GroupId = groupId,
            CrId = crId,
            InitiatorNetworkId = initiatorNetworkId,
            ChangeType = changeType,
            TargetNetworkId = targetNetworkId,
            EligibleVoterNetworkIds = eligibleVotersExcludingInitiator.ToArray(),
            CreatedUtc = DateTime.UtcNow
        };
        await OpenQuorumAsync(request, ct).ConfigureAwait(false);
    }

    private async Task OpenQuorumAsync(OpenGroupQuorumRequest request, CancellationToken ct)
    {
        foreach (var conn in await ReadyConnectionsAsync(ct).ConfigureAwait(false))
        {
            try
            {
                await conn.Api.OpenGroupQuorumAsync(request, ct).ConfigureAwait(false);
                return;
            }
            catch
            {
                // try next
            }
        }
    }

    public async Task<GroupQuorumStatusDto?> GetQuorumStatusAsync(
        string groupId,
        string crId,
        CancellationToken ct = default)
    {
        foreach (var conn in await ReadyConnectionsAsync(ct).ConfigureAwait(false))
        {
            try
            {
                return await conn.Api.GetGroupQuorumStatusAsync(groupId, crId, ct).ConfigureAwait(false);
            }
            catch
            {
                // try next server; a missing session on this server is not fatal
            }
        }

        return null;
    }

    public async Task<GroupQuorumStatusDto?> SubmitEncryptedVoteAsync(
        string groupId,
        string crId,
        string voterNetworkId,
        bool approve,
        byte[] sealedVotePayload,
        CancellationToken ct = default)
    {
        var request = new SubmitGroupVoteRequest
        {
            GroupId = groupId,
            CrId = crId,
            VoterNetworkId = voterNetworkId,
            Approve = approve,
            EncryptedVoteBase64 = Convert.ToBase64String(sealedVotePayload ?? []),
            CreatedUtc = DateTime.UtcNow
        };
        foreach (var conn in await ReadyConnectionsAsync(ct).ConfigureAwait(false))
        {
            try
            {
                return await conn.Api.SubmitGroupVoteAsync(request, ct).ConfigureAwait(false);
            }
            catch
            {
                // try next
            }
        }

        return null;
    }

    public static int RequiredApprovals(int eligibleExcludingInitiator) =>
        GroupQuorumRules.RequiredApprovals(eligibleExcludingInitiator);

    private async Task<IReadOnlyList<MessengerServerConnection>> ReadyConnectionsAsync(CancellationToken ct)
    {
        var list = new List<MessengerServerConnection>();
        foreach (var entity in await _servers.ListAsync(ct).ConfigureAwait(false))
        {
            if (!MessengerServerManager.AllowsTraffic(entity))
                continue;
            var conn = await _servers.EnsureReadyAsync(entity, ct).ConfigureAwait(false);
            if (conn != null && _servers.AllowsTraffic(conn))
                list.Add(conn);
        }

        return list;
    }
}
