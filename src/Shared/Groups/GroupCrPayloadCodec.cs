using System;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TorgLink.Groups;

/// <summary>Minimal sealed CR / StatePublish payload for the local outbox (opaque on the server).</summary>
public static class GroupCrPayloadCodec
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public const byte EnvelopeVersion = 1;

    public static byte[] EncodeStatePublish(
        Guid crId,
        Guid groupId,
        string ownerNetworkId,
        string name,
        string? description,
        GroupAttachmentPolicy policy)
    {
        var body = new StatePublishBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "StatePublish",
            OwnerNetworkId = ownerNetworkId,
            Name = name,
            Description = description,
            Policy = policy,
            CreatedUtc = DateTime.UtcNow
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    public static byte[] EncodeAddMember(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        string targetNetworkId)
    {
        var body = new AddMemberBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "AddMember",
            InitiatorNetworkId = initiatorNetworkId,
            TargetNetworkId = targetNetworkId,
            CreatedUtc = DateTime.UtcNow
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    public static byte[] EncodeApproveMember(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        string targetNetworkId)
    {
        var body = new ApproveMemberBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "ApproveMember",
            InitiatorNetworkId = initiatorNetworkId,
            TargetNetworkId = targetNetworkId,
            CreatedUtc = DateTime.UtcNow
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    /// <summary>Sealed vote body stored encrypted on the server (TRL-102).</summary>
    public static byte[] EncodeVote(
        Guid crId,
        Guid groupId,
        string voterNetworkId,
        bool approve)
    {
        var body = new VoteBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "Vote",
            VoterNetworkId = voterNetworkId,
            Approve = approve,
            CreatedUtc = DateTime.UtcNow
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    public static bool TryReadChangeType(ReadOnlySpan<byte> payload, out string changeType)
    {
        changeType = "";
        try
        {
            using var doc = JsonDocument.Parse(payload.ToArray());
            if (doc.RootElement.TryGetProperty("changeType", out var ct))
            {
                changeType = ct.GetString() ?? "";
                return changeType.Length > 0;
            }
        }
        catch
        {
            // ignore
        }

        return false;
    }

    private sealed class StatePublishBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string OwnerNetworkId { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public GroupAttachmentPolicy? Policy { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    private sealed class AddMemberBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string InitiatorNetworkId { get; set; } = "";
        public string TargetNetworkId { get; set; } = "";
        public DateTime CreatedUtc { get; set; }
    }

    private sealed class ApproveMemberBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string InitiatorNetworkId { get; set; } = "";
        public string TargetNetworkId { get; set; } = "";
        public DateTime CreatedUtc { get; set; }
    }

    private sealed class VoteBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string VoterNetworkId { get; set; } = "";
        public bool Approve { get; set; }
        public DateTime CreatedUtc { get; set; }
    }
}
