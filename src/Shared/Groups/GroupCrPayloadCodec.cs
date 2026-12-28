using System;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShortP2P.Auth.Data;
using ShortP2P.Crypto;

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

    /// <summary>DeleteMessage CR: identifiers only, no message text or attachment bytes (TRL-107).</summary>
    public static byte[] EncodeDeleteMessage(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        Guid targetMessageId,
        string? targetAuthorNetworkId = null,
        IdentityPrivateKey? signerPrivateKey = null,
        DateTime? createdUtc = null)
    {
        if (string.IsNullOrWhiteSpace(initiatorNetworkId))
            throw new ArgumentException("InitiatorNetworkId is required.", nameof(initiatorNetworkId));
        if (signerPrivateKey == null)
            throw new ArgumentNullException(nameof(signerPrivateKey));

        var initiator = initiatorNetworkId.Trim();
        if (!CompressedNetworkId.TryParseShortString(initiator, out var parsedInitiator) ||
            !parsedInitiator.MatchesIdentityPublicKey(signerPrivateKey.PublicKey))
            throw new ArgumentException(
                "InitiatorNetworkId must match the signing identity.", nameof(initiatorNetworkId));
        var targetAuthor = string.IsNullOrWhiteSpace(targetAuthorNetworkId)
            ? null
            : targetAuthorNetworkId.Trim();
        var created = (createdUtc ?? DateTime.UtcNow).ToUniversalTime();
        var signedBytes = BuildDeleteMessageSigningBytes(
            crId, groupId, initiator, targetMessageId, targetAuthor, created);
        var signature = IdentitySign.Sign(signerPrivateKey, signedBytes);
        var body = new DeleteMessageBody
        {
            Version = EnvelopeVersion,
            CrId = crId.ToString("N"),
            GroupId = groupId.ToString("N"),
            ChangeType = "DeleteMessage",
            InitiatorNetworkId = initiator,
            TargetMessageId = targetMessageId.ToString("N"),
            TargetAuthorNetworkId = targetAuthor,
            CreatedUtc = created,
            InitiatorPublicKey = IdentityKeySerializer.SerializePublic(signerPrivateKey.PublicKey),
            Signature = Convert.ToBase64String(signature)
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
            if (!root.TryGetProperty("initiatorPublicKey", out var publicKeyElement))
                return false;
            if (!root.TryGetProperty("signature", out var signatureElement))
                return false;
            var publicKeyJson = publicKeyElement.GetString()?.Trim() ?? "";
            if (!IdentityKeySerializer.TryDeserializePublic(publicKeyJson, out var publicKey))
                return false;
            if (!CompressedNetworkId.TryParseShortString(initiator, out var parsedInitiator) ||
                !parsedInitiator.MatchesIdentityPublicKey(publicKey))
                return false;
            byte[] signature;
            try
            {
                signature = Convert.FromBase64String(signatureElement.GetString() ?? "");
            }
            catch
            {
                return false;
            }
            var signedBytes = BuildDeleteMessageSigningBytes(
                crId, groupId, initiator, targetMessageId, targetAuthor, createdUtc);
            if (!IdentitySign.Verify(publicKey, signedBytes, signature))
                return false;

            message = new GroupDeleteMessageCr
            {
                CrId = crId,
                GroupId = groupId,
                InitiatorNetworkId = initiator,
                TargetMessageId = targetMessageId,
                TargetAuthorNetworkId = targetAuthor,
                CreatedUtc = createdUtc,
                InitiatorPublicKeyJson = publicKeyJson,
                SignatureBase64 = signatureElement.GetString() ?? ""
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool TryGetGuid(JsonElement root, string propertyName, out Guid value)
    {
        value = Guid.Empty;
        if (!root.TryGetProperty(propertyName, out var element))
            return false;
        var raw = element.GetString();
        return !string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out value) && value != Guid.Empty;
    }

    private static byte[] BuildDeleteMessageSigningBytes(
        Guid crId,
        Guid groupId,
        string initiatorNetworkId,
        Guid targetMessageId,
        string? targetAuthorNetworkId,
        DateTime createdUtc)
    {
        var canonical =
            "DeleteMessage|" + EnvelopeVersion.ToString(CultureInfo.InvariantCulture) +
            "|" + crId.ToString("N") +
            "|" + groupId.ToString("N") +
            "|" + initiatorNetworkId +
            "|" + targetMessageId.ToString("N") +
            "|" + (targetAuthorNetworkId ?? "") +
            "|" + createdUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
        return Encoding.UTF8.GetBytes(canonical);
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
        public string InitiatorPublicKey { get; set; } = "";
        public string Signature { get; set; } = "";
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
