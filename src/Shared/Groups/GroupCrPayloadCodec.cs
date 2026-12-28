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

    public static byte[] EncodeBanMember(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        string targetNetworkId,
        BanReasonCode reason,
        string? comment = null,
        DateTime? createdUtc = null)
    {
        if (!BanReasonCatalog.IsValidForNewBan(reason))
            throw new ArgumentException("BanReasonCode 1–15 is required for a new ban.", nameof(reason));
        var body = new MemberChangeBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "BanMember",
            InitiatorNetworkId = initiatorNetworkId,
            TargetNetworkId = targetNetworkId,
            BanReason = (int)reason,
            BanComment = BanReasonCatalog.ClampComment(comment),
            CreatedUtc = (createdUtc ?? DateTime.UtcNow).ToUniversalTime()
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    public static byte[] EncodeUnbanMember(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        string targetNetworkId,
        DateTime? createdUtc = null)
    {
        var body = new MemberChangeBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "UnbanMember",
            InitiatorNetworkId = initiatorNetworkId,
            TargetNetworkId = targetNetworkId,
            CreatedUtc = (createdUtc ?? DateTime.UtcNow).ToUniversalTime()
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    public static byte[] EncodeSetAttachmentPolicy(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        GroupAttachmentPolicy policy,
        DateTime? createdUtc = null)
    {
        if (policy == null)
            throw new ArgumentNullException(nameof(policy));
        var body = new AttachmentPolicyBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "SetAttachmentPolicy",
            InitiatorNetworkId = initiatorNetworkId,
            Policy = new AttachmentPolicyBody.PolicyData
            {
                AllowPhoto = policy.AllowPhoto,
                AllowVideo = policy.AllowVideo,
                AllowVoice = policy.AllowVoice,
                AllowOtherBinary = policy.AllowOtherBinary,
                MaxPhotoBytes = policy.MaxPhotoBytes,
                MaxVideoBytes = policy.MaxVideoBytes,
                MaxVoiceBytes = policy.MaxVoiceBytes,
                MaxOtherBinaryBytes = policy.MaxOtherBinaryBytes
            },
            CreatedUtc = (createdUtc ?? DateTime.UtcNow).ToUniversalTime()
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, JsonOptions));
    }

    /// <summary>DeleteMessage CR: identifiers only, no message text or attachment bytes (TRL-107).</summary>
    public static byte[] EncodeDeleteMessage(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        Guid targetMessageId,
        string? targetAuthorNetworkId = null,
        DateTime? createdUtc = null)
    {
        if (string.IsNullOrWhiteSpace(initiatorNetworkId))
            throw new ArgumentException("InitiatorNetworkId is required.", nameof(initiatorNetworkId));
        var initiator = initiatorNetworkId.Trim();
        var targetAuthor = string.IsNullOrWhiteSpace(targetAuthorNetworkId)
            ? null
            : targetAuthorNetworkId.Trim();
        var created = (createdUtc ?? DateTime.UtcNow).ToUniversalTime();
        var body = new DeleteMessageBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "DeleteMessage",
            InitiatorNetworkId = initiator,
            TargetMessageId = targetMessageId.ToString("N"),
            TargetAuthorNetworkId = targetAuthor,
            CreatedUtc = created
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

    /// <summary>Reads and validates the identifier-only DeleteMessage CR body.</summary>
    public static bool TryReadDeleteMessage(ReadOnlySpan<byte> payload, out GroupDeleteMessageCr? message)
    {
        message = null;
        try
        {
            using var doc = JsonDocument.Parse(payload.ToArray());
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return false;
            if (!root.TryGetProperty("version", out var version) || version.GetByte() != EnvelopeVersion)
                return false;
            if (!root.TryGetProperty("changeType", out var changeType)
                || !string.Equals(changeType.GetString(), "DeleteMessage", StringComparison.Ordinal))
                return false;
            if (!TryGetGuid(root, "crId", out var crId)
                || !TryGetGuid(root, "groupId", out var groupId)
                || !TryGetGuid(root, "targetMessageId", out var targetMessageId))
                return false;
            if (!root.TryGetProperty("initiatorNetworkId", out var initiatorElement))
                return false;
            var initiator = initiatorElement.GetString()?.Trim() ?? "";
            if (initiator.Length == 0)
                return false;

            string? targetAuthor = null;
            if (root.TryGetProperty("targetAuthorNetworkId", out var targetAuthorElement)
                && targetAuthorElement.ValueKind != JsonValueKind.Null)
            {
                targetAuthor = targetAuthorElement.GetString()?.Trim();
                if (string.IsNullOrEmpty(targetAuthor))
                    targetAuthor = null;
            }

            if (!root.TryGetProperty("createdUtc", out var createdElement))
                return false;
            var createdUtc = createdElement.GetDateTime().ToUniversalTime();

            message = new GroupDeleteMessageCr
            {
                CrId = crId,
                GroupId = groupId,
                InitiatorNetworkId = initiator,
                TargetMessageId = targetMessageId,
                TargetAuthorNetworkId = targetAuthor,
                CreatedUtc = createdUtc
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Reads the common CR identity and actor fields; signature is checked by the signed envelope.</summary>
    public static bool TryReadCrHeader(
        ReadOnlySpan<byte> payload,
        out string changeType,
        out Guid crId,
        out Guid groupId,
        out string actorNetworkId)
    {
        changeType = "";
        crId = Guid.Empty;
        groupId = Guid.Empty;
        actorNetworkId = "";
        try
        {
            using var doc = JsonDocument.Parse(payload.ToArray());
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return false;
            if (!root.TryGetProperty("changeType", out var changeTypeElement))
                return false;
            changeType = changeTypeElement.GetString()?.Trim() ?? "";
            if (changeType.Length == 0 ||
                !TryGetGuid(root, "crId", out crId) ||
                !TryGetGuid(root, "groupId", out groupId))
                return false;

            if (root.TryGetProperty("initiatorNetworkId", out var initiatorElement) ||
                root.TryGetProperty("ownerNetworkId", out initiatorElement) ||
                root.TryGetProperty("voterNetworkId", out initiatorElement))
            {
                actorNetworkId = initiatorElement.GetString()?.Trim() ?? "";
            }

            return actorNetworkId.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Reads a validated AddMember/ApproveMember/BanMember/UnbanMember CR body.</summary>
    public static bool TryReadMemberChange(ReadOnlySpan<byte> payload, out GroupMemberChangeCr? change)
    {
        change = null;
        try
        {
            using var doc = JsonDocument.Parse(payload.ToArray());
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("version", out var version) ||
                version.GetByte() != EnvelopeVersion ||
                !root.TryGetProperty("changeType", out var changeTypeElement))
                return false;
            var changeType = changeTypeElement.GetString() ?? "";
            if (changeType is not ("AddMember" or "ApproveMember" or "BanMember" or "UnbanMember"))
                return false;
            if (!TryGetGuid(root, "crId", out var crId) ||
                !TryGetGuid(root, "groupId", out var groupId) ||
                !TryGetNonEmptyString(root, "initiatorNetworkId", out var initiator) ||
                !TryGetNonEmptyString(root, "targetNetworkId", out var target) ||
                !root.TryGetProperty("createdUtc", out var createdElement))
                return false;
            var created = createdElement.GetDateTime().ToUniversalTime();

            BanReasonCode? reason = null;
            string? comment = null;
            if (changeType == "BanMember")
            {
                if (!root.TryGetProperty("banReason", out var reasonElement) ||
                    !reasonElement.TryGetInt32(out var reasonValue) ||
                    !BanReasonCatalog.IsValidForNewBan((BanReasonCode)reasonValue))
                    return false;
                reason = (BanReasonCode)reasonValue;
                if (root.TryGetProperty("banComment", out var commentElement) &&
                    commentElement.ValueKind != JsonValueKind.Null)
                    comment = BanReasonCatalog.ClampComment(commentElement.GetString());
            }

            change = new GroupMemberChangeCr
            {
                CrId = crId,
                GroupId = groupId,
                ChangeType = changeType,
                InitiatorNetworkId = initiator,
                TargetNetworkId = target,
                CreatedUtc = created,
                BanReason = reason,
                BanComment = comment
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Reads a validated SetAttachmentPolicy CR body.</summary>
    public static bool TryReadAttachmentPolicy(
        ReadOnlySpan<byte> payload,
        out GroupAttachmentPolicyCr? change)
    {
        change = null;
        try
        {
            using var doc = JsonDocument.Parse(payload.ToArray());
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("version", out var version) ||
                version.GetByte() != EnvelopeVersion ||
                !root.TryGetProperty("changeType", out var changeTypeElement) ||
                !string.Equals(changeTypeElement.GetString(), "SetAttachmentPolicy", StringComparison.Ordinal) ||
                !TryGetGuid(root, "crId", out var crId) ||
                !TryGetGuid(root, "groupId", out var groupId) ||
                !TryGetNonEmptyString(root, "initiatorNetworkId", out var initiator) ||
                !root.TryGetProperty("createdUtc", out var createdElement) ||
                !root.TryGetProperty("policy", out var policyElement) ||
                policyElement.ValueKind != JsonValueKind.Object)
                return false;

            if (!TryGetBool(policyElement, "allowPhoto", out var allowPhoto) ||
                !TryGetBool(policyElement, "allowVideo", out var allowVideo) ||
                !TryGetBool(policyElement, "allowVoice", out var allowVoice) ||
                !TryGetBool(policyElement, "allowOtherBinary", out var allowOtherBinary) ||
                !TryGetNonNegativeInt(policyElement, "maxPhotoBytes", out var maxPhoto) ||
                !TryGetNonNegativeInt(policyElement, "maxVideoBytes", out var maxVideo) ||
                !TryGetNonNegativeInt(policyElement, "maxVoiceBytes", out var maxVoice) ||
                !TryGetNonNegativeInt(policyElement, "maxOtherBinaryBytes", out var maxOther))
                return false;

            change = new GroupAttachmentPolicyCr
            {
                CrId = crId,
                GroupId = groupId,
                InitiatorNetworkId = initiator,
                CreatedUtc = createdElement.GetDateTime().ToUniversalTime(),
                Policy = new GroupAttachmentPolicy
                {
                    AllowPhoto = allowPhoto,
                    AllowVideo = allowVideo,
                    AllowVoice = allowVoice,
                    AllowOtherBinary = allowOtherBinary,
                    MaxPhotoBytes = maxPhoto,
                    MaxVideoBytes = maxVideo,
                    MaxVoiceBytes = maxVoice,
                    MaxOtherBinaryBytes = maxOther
                }
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryGetNonEmptyString(JsonElement root, string propertyName, out string value)
    {
        value = "";
        if (!root.TryGetProperty(propertyName, out var element) || element.ValueKind != JsonValueKind.String)
            return false;
        value = element.GetString()?.Trim() ?? "";
        return value.Length > 0;
    }

    private static bool TryGetBool(JsonElement root, string propertyName, out bool value)
    {
        value = false;
        if (!root.TryGetProperty(propertyName, out var element) ||
            element.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            return false;
        value = element.GetBoolean();
        return true;
    }

    private static bool TryGetNonNegativeInt(JsonElement root, string propertyName, out int value)
    {
        value = 0;
        if (!root.TryGetProperty(propertyName, out var element) ||
            !element.TryGetInt32(out value) || value < 0)
            return false;
        return true;
    }

    private static bool TryGetGuid(JsonElement root, string propertyName, out Guid value)
    {
        value = Guid.Empty;
        if (!root.TryGetProperty(propertyName, out var element))
            return false;
        var raw = element.GetString();
        return !string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out value) && value != Guid.Empty;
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

    private sealed class DeleteMessageBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string InitiatorNetworkId { get; set; } = "";
        public string TargetMessageId { get; set; } = "";
        public string? TargetAuthorNetworkId { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    private sealed class MemberChangeBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string InitiatorNetworkId { get; set; } = "";
        public string TargetNetworkId { get; set; } = "";
        public int? BanReason { get; set; }
        public string? BanComment { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    private sealed class AttachmentPolicyBody
    {
        public byte Version { get; set; }
        public string CrId { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string ChangeType { get; set; } = "";
        public string InitiatorNetworkId { get; set; } = "";
        public PolicyData Policy { get; set; } = new();
        public DateTime CreatedUtc { get; set; }

        public sealed class PolicyData
        {
            public bool AllowPhoto { get; set; }
            public bool AllowVideo { get; set; }
            public bool AllowVoice { get; set; }
            public bool AllowOtherBinary { get; set; }
            public int MaxPhotoBytes { get; set; }
            public int MaxVideoBytes { get; set; }
            public int MaxVoiceBytes { get; set; }
            public int MaxOtherBinaryBytes { get; set; }
        }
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
