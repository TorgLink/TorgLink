using System.Text;
using System.Text.Json.Nodes;
using ShortP2P.Auth.Data;
using ShortP2P.Crypto;
using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class GroupSignedEnvelopeCodecTests
{
    [Fact]
    public void Encode_then_TryReadVerified_round_trips_and_preserves_body()
    {
        var identity = NewIdentity();
        var groupId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var created = new DateTime(2026, 12, 28, 19, 0, 0, DateTimeKind.Utc);
        var body = Encoding.UTF8.GetBytes("GLMSG|test|0||hello");

        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindMessage,
            groupId,
            subjectId,
            identity.NetworkId,
            body,
            identity.PrivateKey,
            created);

        Assert.True(GroupSignedEnvelopeCodec.TryReadVerified(payload, out var envelope, out var error));
        Assert.NotNull(envelope);
        Assert.Equal("", error);
        Assert.Equal(GroupSignedEnvelopeCodec.KindMessage, envelope!.Kind);
        Assert.Equal(groupId, envelope.GroupId);
        Assert.Equal(subjectId, envelope.SubjectId);
        Assert.Equal(identity.NetworkId, envelope.SenderNetworkId);
        Assert.Equal(created, envelope.CreatedUtc);
        Assert.Equal(body, envelope.Body);
    }

    [Fact]
    public void Encode_rejects_sender_network_id_not_derived_from_signing_key()
    {
        var signer = NewIdentity();
        var other = NewIdentity();

        Assert.Throws<ArgumentException>(() => GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest,
            Guid.NewGuid(),
            Guid.NewGuid(),
            other.NetworkId,
            [1, 2, 3],
            signer.PrivateKey));
    }

    [Fact]
    public void TryReadVerified_rejects_tampered_body()
    {
        var identity = NewIdentity();
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindMessage,
            Guid.NewGuid(),
            Guid.NewGuid(),
            identity.NetworkId,
            [1, 2, 3],
            identity.PrivateKey);
        var json = JsonNode.Parse(payload)!;
        json["bodyBase64"] = Convert.ToBase64String([4, 5, 6]);

        Assert.False(GroupSignedEnvelopeCodec.TryReadVerified(
            Encoding.UTF8.GetBytes(json.ToJsonString()), out _, out var error));
        Assert.Equal("signature_mismatch", error);
    }

    [Fact]
    public void TryReadVerified_rejects_tampered_signature()
    {
        var identity = NewIdentity();
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest,
            Guid.NewGuid(),
            Guid.NewGuid(),
            identity.NetworkId,
            [7, 8, 9],
            identity.PrivateKey);
        var json = JsonNode.Parse(payload)!;
        json["signature"] = Convert.ToBase64String(new byte[64]);

        Assert.False(GroupSignedEnvelopeCodec.TryReadVerified(
            Encoding.UTF8.GetBytes(json.ToJsonString()), out _, out var error));
        Assert.Equal("signature_mismatch", error);
    }

    [Fact]
    public void TryReadVerified_rejects_tampered_group_id()
    {
        var identity = NewIdentity();
        var groupId = Guid.NewGuid();
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest,
            groupId,
            Guid.NewGuid(),
            identity.NetworkId,
            [1, 2, 3],
            identity.PrivateKey);
        var json = JsonNode.Parse(payload)!;
        json["groupId"] = Guid.NewGuid().ToString("N");

        Assert.False(GroupSignedEnvelopeCodec.TryReadVerified(
            Encoding.UTF8.GetBytes(json.ToJsonString()), out _, out var error));
        Assert.Equal("signature_mismatch", error);
    }

    [Fact]
    public void TryParseUnverified_returns_metadata_for_reject_vote_even_with_bad_signature()
    {
        var identity = NewIdentity();
        var crateId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest,
            groupId,
            crateId,
            identity.NetworkId,
            [1, 2, 3],
            identity.PrivateKey);
        var json = JsonNode.Parse(payload)!;
        json["signature"] = Convert.ToBase64String(new byte[64]);

        Assert.True(GroupSignedEnvelopeCodec.TryParseUnverified(
            Encoding.UTF8.GetBytes(json.ToJsonString()), out var envelope));
        Assert.NotNull(envelope);
        Assert.Equal(crateId, envelope!.SubjectId);
        Assert.Equal(groupId, envelope.GroupId);
        Assert.False(GroupSignedEnvelopeCodec.Verify(envelope, out _));
    }

    private static (IdentityPrivateKey PrivateKey, string NetworkId) NewIdentity()
    {
        var keyPair = P2PCrypto.GenerateKeyPair();
        return (keyPair.PrivateKey,
            CompressedNetworkId.FromIdentityPublicKey(keyPair.PublicKey).ToShortString());
    }
}
