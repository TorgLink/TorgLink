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
}
