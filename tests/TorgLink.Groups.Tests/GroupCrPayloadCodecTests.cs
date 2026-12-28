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

    [Fact]
    public void BanMember_round_trip_preserves_target_reason_and_comment()
    {
        var crId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var created = new DateTime(2026, 12, 28, 19, 0, 0, DateTimeKind.Utc);
        var payload = GroupCrPayloadCodec.EncodeBanMember(
            crId, groupId, "owner", "target", BanReasonCode.Spam, " repeat ", created);

        Assert.True(GroupCrPayloadCodec.TryReadMemberChange(payload, out var change));
        Assert.NotNull(change);
        Assert.Equal("BanMember", change!.ChangeType);
        Assert.Equal(crId, change.CrId);
        Assert.Equal(groupId, change.GroupId);
        Assert.Equal("owner", change.InitiatorNetworkId);
        Assert.Equal("target", change.TargetNetworkId);
        Assert.Equal(BanReasonCode.Spam, change.BanReason);
        Assert.Equal("repeat", change.BanComment);
        Assert.Equal(created, change.CreatedUtc);
    }

    [Fact]
    public void UnbanMember_round_trip_has_no_ban_fields()
    {
        var payload = GroupCrPayloadCodec.EncodeUnbanMember(
            Guid.NewGuid(), Guid.NewGuid(), "owner", "target");

        Assert.True(GroupCrPayloadCodec.TryReadMemberChange(payload, out var change));
        Assert.NotNull(change);
        Assert.Equal("UnbanMember", change!.ChangeType);
        Assert.Null(change.BanReason);
        Assert.Null(change.BanComment);
    }

    [Fact]
    public void SetAttachmentPolicy_round_trip_preserves_policy()
    {
        var crId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var created = new DateTime(2026, 12, 28, 19, 0, 0, DateTimeKind.Utc);
        var payload = GroupCrPayloadCodec.EncodeSetAttachmentPolicy(
            crId,
            groupId,
            "owner",
            new GroupAttachmentPolicy
            {
                AllowPhoto = false,
                AllowVideo = true,
                AllowVoice = false,
                AllowOtherBinary = true,
                MaxPhotoBytes = 100,
                MaxVideoBytes = 200,
                MaxVoiceBytes = 300,
                MaxOtherBinaryBytes = 400
            },
            created);

        Assert.True(GroupCrPayloadCodec.TryReadAttachmentPolicy(payload, out var change));
        Assert.NotNull(change);
        Assert.Equal(crId, change!.CrId);
        Assert.Equal(groupId, change.GroupId);
        Assert.Equal("owner", change.InitiatorNetworkId);
        Assert.Equal(created, change.CreatedUtc);
        Assert.False(change.Policy.AllowPhoto);
        Assert.True(change.Policy.AllowVideo);
        Assert.False(change.Policy.AllowVoice);
        Assert.True(change.Policy.AllowOtherBinary);
        Assert.Equal(100, change.Policy.MaxPhotoBytes);
        Assert.Equal(200, change.Policy.MaxVideoBytes);
        Assert.Equal(300, change.Policy.MaxVoiceBytes);
        Assert.Equal(400, change.Policy.MaxOtherBinaryBytes);
    }

    [Fact]
    public void SetAttachmentPolicy_rejects_negative_or_missing_limits()
    {
        var crId = Guid.NewGuid();
        var groupId = Guid.NewGuid();
        var payload = Encoding.UTF8.GetBytes(
            "{\"version\":1,\"crId\":\"" + crId.ToString("N") + "\",\"groupId\":\""
            + groupId.ToString("N") + "\",\"changeType\":\"SetAttachmentPolicy\","
            + "\"initiatorNetworkId\":\"owner\",\"createdUtc\":\"2026-12-28T19:00:00Z\","
            + "\"policy\":{\"allowPhoto\":true,\"allowVideo\":true,\"allowVoice\":true,"
            + "\"allowOtherBinary\":true,\"maxPhotoBytes\":-1,\"maxVideoBytes\":1,"
            + "\"maxVoiceBytes\":1,\"maxOtherBinaryBytes\":1}}");

        Assert.False(GroupCrPayloadCodec.TryReadAttachmentPolicy(payload, out _));
    }
}
