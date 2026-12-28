using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class StubGroupServiceMessageTests
{
    [Fact]
    public async Task Author_can_edit_own_message_in_place()
    {
        var (service, groupId) = await CreateGroupAsync();
        var messageId = Guid.NewGuid();
        await service.AppendLocalMessageAsync(groupId, new GroupLocalMessage
        {
            MessageId = messageId,
            SenderNetworkId = "owner",
            SenderDisplayName = "Owner",
            Text = "before",
            Kind = GroupLocalMessageKind.Text
        });

        var actions = await service.GetMessageActionsAsync(groupId, messageId);
        Assert.True(actions.CanEdit);
        Assert.True(actions.CanDelete);
        Assert.False(actions.DeleteRequiresQuorum);

        await service.EditLocalMessageAsync(groupId, messageId, "  after  ");

        var message = Assert.Single(await service.ListLocalMessagesAsync(groupId));
        Assert.Equal(messageId, message.MessageId);
        Assert.Equal("after", message.Text);
        Assert.True(message.IsEdited);
        Assert.NotNull(message.EditedUtc);
        Assert.False(string.IsNullOrWhiteSpace(message.EditId));
    }

    [Fact]
    public async Task Owner_cannot_edit_another_authors_message_but_can_request_its_deletion()
    {
        var (service, groupId) = await CreateGroupAsync();
        var messageId = Guid.NewGuid();
        await service.AppendLocalMessageAsync(groupId, new GroupLocalMessage
        {
            MessageId = messageId,
            SenderNetworkId = "author",
            SenderDisplayName = "Author",
            Text = "published",
            Kind = GroupLocalMessageKind.Text
        });

        var actions = await service.GetMessageActionsAsync(groupId, messageId);
        Assert.False(actions.CanEdit);
        Assert.True(actions.CanDelete);
        Assert.True(actions.DeleteRequiresQuorum);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.EditLocalMessageAsync(groupId, messageId, "rewritten"));
        await service.RequestDeleteMessageAsync(groupId, messageId);

        var message = Assert.Single(await service.ListLocalMessagesAsync(groupId));
        Assert.True(message.IsDeletePending);
        Assert.Contains("published", message.Text, StringComparison.Ordinal);
        Assert.NotNull(message.PendingDeleteCrId);
    }

    [Fact]
    public async Task Self_delete_removes_message_from_visible_feed()
    {
        var (service, groupId) = await CreateGroupAsync();
        var messageId = Guid.NewGuid();
        await service.AppendLocalMessageAsync(groupId, new GroupLocalMessage
        {
            MessageId = messageId,
            SenderNetworkId = "owner",
            SenderDisplayName = "Owner",
            Text = "remove me",
            Kind = GroupLocalMessageKind.Text
        });

        await service.RequestDeleteMessageAsync(groupId, messageId);

        Assert.Empty(await service.ListLocalMessagesAsync(groupId));
        var actions = await service.GetMessageActionsAsync(groupId, messageId);
        Assert.False(actions.CanEdit);
        Assert.False(actions.CanDelete);
        await service.RequestDeleteMessageAsync(groupId, messageId);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AppendLocalMessageAsync(
            groupId,
            new GroupLocalMessage
            {
                MessageId = messageId,
                SenderNetworkId = "owner",
                SenderDisplayName = "Owner",
                Text = "replayed",
                Kind = GroupLocalMessageKind.Text
            }));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.EditLocalMessageAsync(groupId, messageId, "late edit"));
    }

    [Fact]
    public async Task Empty_edit_is_rejected_and_keeps_message_text()
    {
        var (service, groupId) = await CreateGroupAsync();
        var messageId = Guid.NewGuid();
        await service.AppendLocalMessageAsync(groupId, new GroupLocalMessage
        {
            MessageId = messageId,
            SenderNetworkId = "owner",
            SenderDisplayName = "Owner",
            Text = "keep",
            Kind = GroupLocalMessageKind.Text
        });

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.EditLocalMessageAsync(groupId, messageId, "   "));

        var message = Assert.Single(await service.ListLocalMessagesAsync(groupId));
        Assert.Equal("keep", message.Text);
        Assert.False(message.IsEdited);
    }

    private static async Task<(StubGroupService Service, Guid GroupId)> CreateGroupAsync()
    {
        var service = new StubGroupService();
        service.SetLocalIdentity("owner", "Owner");
        var group = await service.CreateGroupAsync(new CreateGroupRequest { Name = "Test group" });
        return (service, group.GroupId);
    }
}
