using System.Text;
using ShortP2P.Auth.Data;
using ShortP2P.Client.Data;
using ShortP2P.Crypto;
using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class GroupCrPayloadCodecTests
{
    [Fact]
    public void DeleteMessage_round_trip_preserves_identifiers_and_verifies_signature()
    {
        var signer = NewIdentity();
        var targetAuthor = NewIdentity().NetworkId;
        var crId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var groupId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var messageId = Guid.Parse("99999999-8888-7777-6666-555555555555");
        var created = new DateTime(2026, 12, 28, 19, 0, 0, DateTimeKind.Utc);

        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, signer.NetworkId, messageId, targetAuthor, signer.PrivateKey, created);

        Assert.True(GroupCrPayloadCodec.TryReadChangeType(payload, out var changeType));
        Assert.Equal(GroupCrChangeType.DeleteMessage, changeType);
        Assert.True(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out var message));
        Assert.NotNull(message);
        Assert.Equal(crId, message!.CrId);
        Assert.Equal(groupId, message.GroupId);
        Assert.Equal(signer.NetworkId, message.InitiatorNetworkId);
        Assert.Equal(messageId, message.TargetMessageId);
        Assert.Equal(targetAuthor, message.TargetAuthorNetworkId);
        Assert.Equal(created, message.CreatedUtc);
        Assert.False(string.IsNullOrWhiteSpace(message.InitiatorPublicKeyJson));
        Assert.False(string.IsNullOrWhiteSpace(message.SignatureBase64));

        var json = Encoding.UTF8.GetString(payload);
        Assert.DoesNotContain("message text", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"changeType\":\"DeleteMessage\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteMessage_accepts_missing_optional_author()
    {
        var signer = NewIdentity();
        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            Guid.NewGuid(), Guid.NewGuid(), signer.NetworkId, Guid.NewGuid(), null, signer.PrivateKey);

        Assert.True(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out var message));
        Assert.NotNull(message);
        Assert.Null(message!.TargetAuthorNetworkId);
    }

    [Fact]
    public void DeleteMessage_rejects_signer_network_id_mismatch()
    {
        var signer = NewIdentity();
        var other = NewIdentity();

        Assert.Throws<ArgumentException>(() => GroupCrPayloadCodec.EncodeDeleteMessage(
            Guid.NewGuid(), Guid.NewGuid(), other.NetworkId, Guid.NewGuid(), null, signer.PrivateKey));
    }

    [Fact]
    public void DeleteMessage_rejects_tampered_group_id()
    {
        var signer = NewIdentity();
        var groupId = Guid.NewGuid();
        var otherGroupId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            Guid.NewGuid(), groupId, signer.NetworkId, Guid.NewGuid(), signer.NetworkId, signer.PrivateKey);
        var tampered = Encoding.UTF8.GetString(payload)
            .Replace(groupId.ToString("N"), otherGroupId.ToString("N"), StringComparison.Ordinal);

        Assert.False(GroupCrPayloadCodec.TryReadDeleteMessage(
            Encoding.UTF8.GetBytes(tampered), out _));
    }

    [Fact]
    public void TryReadDeleteMessage_rejects_another_change_type()
    {
        var payload = GroupCrPayloadCodec.EncodeAddMember(
            Guid.NewGuid(), Guid.NewGuid(), "owner", "target");

        Assert.False(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out var message));
        Assert.Null(message);
    }

    [Fact]
    public void TryReadDeleteMessage_rejects_malformed_or_empty_payload()
    {
        Assert.False(GroupCrPayloadCodec.TryReadDeleteMessage([], out _));
        Assert.False(GroupCrPayloadCodec.TryReadDeleteMessage(
            Encoding.UTF8.GetBytes("{\"changeType\":\"DeleteMessage\""), out _));
    }

    [Fact]
    public void TryReadDeleteMessage_rejects_empty_identifier_fields()
    {
        var payload = Encoding.UTF8.GetBytes(
            "{\"version\":1,\"crId\":\"\",\"groupId\":\"aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee\","
            + "\"changeType\":\"DeleteMessage\",\"initiatorNetworkId\":\"owner\","
            + "\"targetMessageId\":\"99999999-8888-7777-6666-555555555555\","
            + "\"createdUtc\":\"2026-12-28T19:00:00Z\"}");

        Assert.False(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out _));
    }

    private static (IdentityPrivateKey PrivateKey, string NetworkId) NewIdentity()
    {
        var keyPair = P2PCrypto.GenerateKeyPair();
        return (keyPair.PrivateKey,
            CompressedNetworkId.FromIdentityPublicKey(keyPair.PublicKey).ToShortString());
    }
}
