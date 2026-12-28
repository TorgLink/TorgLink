using System.Text;
using ShortP2P.Client.Data;
using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class GroupCrPayloadCodecTests
{
    [Fact]
    public void DeleteMessage_round_trip_preserves_identifiers_and_no_body()
    {
        var crId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var groupId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var messageId = Guid.Parse("99999999-8888-7777-6666-555555555555");
        var created = new DateTime(2026, 12, 28, 19, 0, 0, DateTimeKind.Utc);

        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, "owner", messageId, "author", created);

        Assert.True(GroupCrPayloadCodec.TryReadChangeType(payload, out var changeType));
        Assert.Equal(GroupCrChangeType.DeleteMessage, changeType);
        Assert.True(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out var message));
        Assert.NotNull(message);
        Assert.Equal(crId, message!.CrId);
        Assert.Equal(groupId, message.GroupId);
        Assert.Equal("owner", message.InitiatorNetworkId);
        Assert.Equal(messageId, message.TargetMessageId);
        Assert.Equal("author", message.TargetAuthorNetworkId);
        Assert.Equal(created, message.CreatedUtc);

        var json = Encoding.UTF8.GetString(payload);
        Assert.DoesNotContain("message text", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"changeType\":\"DeleteMessage\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteMessage_accepts_missing_optional_author()
    {
        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            Guid.NewGuid(), Guid.NewGuid(), "owner", Guid.NewGuid());

        Assert.True(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out var message));
        Assert.NotNull(message);
        Assert.Null(message!.TargetAuthorNetworkId);
    }

    [Fact]
    public void TryReadCrHeader_reads_common_identity_and_initiator()
    {
        var crId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeApproveMember(crId, groupId, "owner", "newbie");

        Assert.True(GroupCrPayloadCodec.TryReadCrHeader(
            payload, out var changeType, out var parsedCrId, out var parsedGroupId, out var actor));
        Assert.Equal("ApproveMember", changeType);
        Assert.Equal(crId, parsedCrId);
        Assert.Equal(groupId, parsedGroupId);
        Assert.Equal("owner", actor);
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
}
