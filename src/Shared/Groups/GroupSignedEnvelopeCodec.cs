using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ShortP2P.Auth.Data;
using ShortP2P.Crypto;

namespace TorgLink.Groups;

/// <summary>
/// Signs and verifies the common group envelope. The signature covers common routing
/// metadata and a SHA-256 hash of the body; the body contains all type-specific fields
/// (including message text, attachment bytes, target ids, and target author).
/// </summary>
public static class GroupSignedEnvelopeCodec
{
    public const byte EnvelopeVersion = 1;
    public const string KindMessage = "Msg";
    public const string KindChangeRequest = "Cr";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static byte[] Encode(
        string kind,
        Guid groupId,
        Guid subjectId,
        string senderNetworkId,
        byte[] body,
        IdentityPrivateKey signerPrivateKey,
        DateTime? createdUtc = null)
    {
        if (signerPrivateKey == null)
            throw new ArgumentNullException(nameof(signerPrivateKey));
        if (body == null)
            throw new ArgumentNullException(nameof(body));
        if (kind is not (KindMessage or KindChangeRequest))
            throw new ArgumentException("Kind must be Msg or Cr.", nameof(kind));
        if (groupId == Guid.Empty || subjectId == Guid.Empty)
            throw new ArgumentException("GroupId and SubjectId are required.");
        if (string.IsNullOrWhiteSpace(senderNetworkId))
            throw new ArgumentException("SenderNetworkId is required.", nameof(senderNetworkId));

        var sender = senderNetworkId.Trim();
        if (!CompressedNetworkId.TryParseShortString(sender, out var parsedSender) ||
            !parsedSender.MatchesIdentityPublicKey(signerPrivateKey.PublicKey))
            throw new ArgumentException(
                "SenderNetworkId must match the signing identity.", nameof(senderNetworkId));

        var created = (createdUtc ?? DateTime.UtcNow).ToUniversalTime();
        var bodyHash = ComputeBodyHashHex(body);
        var signedBytes = BuildCanonicalBytes(kind, groupId, subjectId, sender, created, bodyHash);
        var signature = IdentitySign.Sign(signerPrivateKey, signedBytes);
        var payload = new EnvelopeBody
        {
            Version = EnvelopeVersion,
            Kind = kind,
            GroupId = groupId.ToString("N"),
            SubjectId = subjectId.ToString("N"),
            SenderNetworkId = sender,
            CreatedUtc = created,
            BodyBase64 = Convert.ToBase64String(body),
            SenderPublicKey = IdentityKeySerializer.SerializePublic(signerPrivateKey.PublicKey),
            Signature = Convert.ToBase64String(signature)
        };
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOptions));
    }

    /// <summary>Parses the envelope metadata without trusting its contents.</summary>
    public static bool TryParseUnverified(ReadOnlySpan<byte> payload, out GroupSignedEnvelope? envelope)
    {
        envelope = null;
        try
        {
            using var doc = JsonDocument.Parse(payload.ToArray());
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return false;
            if (!root.TryGetProperty("version", out var versionElement) ||
                versionElement.GetByte() != EnvelopeVersion)
                return false;
            if (!root.TryGetProperty("kind", out var kindElement))
                return false;
            var kind = kindElement.GetString() ?? "";
            if (kind is not (KindMessage or KindChangeRequest))
                return false;
            if (!TryGetGuid(root, "groupId", out var groupId) ||
                !TryGetGuid(root, "subjectId", out var subjectId))
                return false;
            if (!root.TryGetProperty("senderNetworkId", out var senderElement))
                return false;
            var sender = senderElement.GetString()?.Trim() ?? "";
            if (sender.Length == 0)
                return false;
            if (!root.TryGetProperty("createdUtc", out var createdElement))
                return false;
            var created = createdElement.GetDateTime().ToUniversalTime();
            if (!root.TryGetProperty("bodyBase64", out var bodyElement))
                return false;
            byte[] body;
            try
            {
                body = Convert.FromBase64String(bodyElement.GetString() ?? "");
            }
            catch
            {
                return false;
            }
            if (!root.TryGetProperty("senderPublicKey", out var publicKeyElement) ||
                !root.TryGetProperty("signature", out var signatureElement))
                return false;
            var publicKey = publicKeyElement.GetString()?.Trim() ?? "";
            var signature = signatureElement.GetString()?.Trim() ?? "";
            if (publicKey.Length == 0 || signature.Length == 0)
                return false;

            envelope = new GroupSignedEnvelope
            {
                Version = EnvelopeVersion,
                Kind = kind,
                GroupId = groupId,
                SubjectId = subjectId,
                SenderNetworkId = sender,
                CreatedUtc = created,
                SenderPublicKeyJson = publicKey,
                SignatureBase64 = signature,
                Body = body
            };
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool Verify(GroupSignedEnvelope envelope, out string error)
    {
        error = "";
        if (envelope == null)
        {
            error = "missing_envelope";
            return false;
        }
        if (envelope.Version != EnvelopeVersion)
        {
            error = "unsupported_version";
            return false;
        }
        if (envelope.GroupId == Guid.Empty || envelope.SubjectId == Guid.Empty ||
            string.IsNullOrWhiteSpace(envelope.SenderNetworkId))
        {
            error = "missing_identity";
            return false;
        }
        if (!IdentityKeySerializer.TryDeserializePublic(envelope.SenderPublicKeyJson, out var publicKey))
        {
            error = "invalid_public_key";
            return false;
        }
        if (!CompressedNetworkId.TryParseShortString(envelope.SenderNetworkId, out var senderId) ||
            !senderId.MatchesIdentityPublicKey(publicKey))
        {
            error = "network_id_key_mismatch";
            return false;
        }
        byte[] signature;
        try
        {
            signature = Convert.FromBase64String(envelope.SignatureBase64);
        }
        catch
        {
            error = "invalid_signature_encoding";
            return false;
        }
        var bodyHash = ComputeBodyHashHex(envelope.Body);
        var signedBytes = BuildCanonicalBytes(
            envelope.Kind,
            envelope.GroupId,
            envelope.SubjectId,
            envelope.SenderNetworkId,
            envelope.CreatedUtc,
            bodyHash);
        if (!IdentitySign.Verify(publicKey, signedBytes, signature))
        {
            error = "signature_mismatch";
            return false;
        }

        return true;
    }

    public static bool TryReadVerified(
        ReadOnlySpan<byte> payload,
        out GroupSignedEnvelope? envelope,
        out string error)
    {
        if (!TryParseUnverified(payload, out envelope))
        {
            error = "malformed_envelope";
            return false;
        }
        return Verify(envelope!, out error);
    }

    private static byte[] BuildCanonicalBytes(
        string kind,
        Guid groupId,
        Guid subjectId,
        string senderNetworkId,
        DateTime createdUtc,
        string bodyHashHex)
    {
        var canonical =
            "GroupEnvelope|" + EnvelopeVersion.ToString(CultureInfo.InvariantCulture) +
            "|" + kind +
            "|" + groupId.ToString("N") +
            "|" + subjectId.ToString("N") +
            "|" + senderNetworkId +
            "|" + createdUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) +
            "|" + bodyHashHex;
        return Encoding.UTF8.GetBytes(canonical);
    }

    private static string ComputeBodyHashHex(byte[] body)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(body ?? []);
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
            sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return sb.ToString();
    }

    private static bool TryGetGuid(JsonElement root, string propertyName, out Guid value)
    {
        value = Guid.Empty;
        if (!root.TryGetProperty(propertyName, out var element))
            return false;
        var raw = element.GetString();
        return !string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out value) && value != Guid.Empty;
    }

    private sealed class EnvelopeBody
    {
        public byte Version { get; set; }
        public string Kind { get; set; } = "";
        public string GroupId { get; set; } = "";
        public string SubjectId { get; set; } = "";
        public string SenderNetworkId { get; set; } = "";
        public DateTime CreatedUtc { get; set; }
        public string BodyBase64 { get; set; } = "";
        public string SenderPublicKey { get; set; } = "";
        public string Signature { get; set; } = "";
    }
}
