using System.Text;
using System.Text.Json.Nodes;
using ShortP2P.Auth;
using ShortP2P.Auth.Data;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using ShortP2P.Crypto;
using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class SqliteGroupServiceIncomingTests
{
    [Fact]
    public async Task Incoming_self_delete_hard_deletes_message_and_keeps_only_marker()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var messageId = await env.SeedMessageAsync(groupKey, env.AliceNetworkId, "secret text");

        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, env.AliceNetworkId, messageId, env.AliceNetworkId, DateTime.UtcNow);
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);
        var accepted = await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, payload, DateTime.UtcNow);

        Assert.True(accepted);
        Assert.Null(await env.Repo.GetLocalMessageAsync(env.User.Id, messageId.ToString("N")));
        Assert.True(await env.Repo.IsMessageDeletedAsync(env.User.Id, groupKey, messageId.ToString("N")));
        Assert.Empty(await env.Service.ListLocalMessagesAsync(groupId));
    }

    [Fact]
    public async Task Incoming_moderation_delete_stays_pending_until_acceptance_then_hard_deletes()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var messageId = await env.SeedMessageAsync(groupKey, env.User.NetworkIdShort, "bob's message");

        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, env.AliceNetworkId, messageId, env.User.NetworkIdShort, DateTime.UtcNow);
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);
        Assert.True(GroupCrPayloadCodec.TryReadDeleteMessage(body, out var cr));
        Assert.NotNull(cr);

        var accepted = await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, payload, DateTime.UtcNow);
        Assert.True(accepted);
        Assert.NotNull(await env.Repo.GetLocalMessageAsync(env.User.Id, messageId.ToString("N")));
        Assert.Single(await env.Repo.ListPendingDeleteCrsAsync(env.User.Id));

        // ProcessDeleteMessageQuorumsAsync calls this only after the server reports QuorumMet.
        await env.Service.ApplyAcceptedDeleteCrAsync(env.User, groupKey, cr!, CancellationToken.None);

        Assert.Null(await env.Repo.GetLocalMessageAsync(env.User.Id, messageId.ToString("N")));
        Assert.True(await env.Repo.IsMessageDeletedAsync(env.User.Id, groupKey, messageId.ToString("N")));
        Assert.Empty(await env.Repo.ListPendingDeleteCrsAsync(env.User.Id));
    }

    [Fact]
    public async Task Incoming_add_is_persisted_for_an_active_member()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var messageId = Guid.NewGuid();
        var body = Encoding.UTF8.GetBytes($"GLMSG|{groupKey}|0||hello from alice");
        var payload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindMessage, groupId, messageId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);

        var accepted = await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, messageId.ToString("N"), env.AliceNetworkId, payload, DateTime.UtcNow);

        Assert.True(accepted);
        var message = Assert.Single(await env.Service.ListLocalMessagesAsync(groupId));
        Assert.Equal(messageId, message.MessageId);
        Assert.Equal(env.AliceNetworkId, message.SenderNetworkId);
        Assert.Equal("hello from alice", message.Text);
        Assert.False(message.IsOutgoing);
    }

    [Fact]
    public async Task Self_delete_before_add_is_applied_when_the_authors_add_arrives()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var messageId = Guid.NewGuid();
        var crId = Guid.NewGuid();
        var crBody = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, env.AliceNetworkId, messageId, env.AliceNetworkId, DateTime.UtcNow);
        var crPayload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, crBody, env.AlicePrivateKey, DateTime.UtcNow);

        Assert.True(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, crPayload, DateTime.UtcNow));
        Assert.Single(await env.Repo.ListPendingDeleteCrsAsync(env.User.Id));

        var addBody = Encoding.UTF8.GetBytes($"GLMSG|{groupKey}|0||late content");
        var addPayload = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindMessage, groupId, messageId,
            env.AliceNetworkId, addBody, env.AlicePrivateKey, DateTime.UtcNow);
        Assert.True(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, messageId.ToString("N"), env.AliceNetworkId, addPayload, DateTime.UtcNow));

        Assert.Null(await env.Repo.GetLocalMessageAsync(env.User.Id, messageId.ToString("N")));
        Assert.True(await env.Repo.IsMessageDeletedAsync(env.User.Id, groupKey, messageId.ToString("N")));
        Assert.Empty(await env.Repo.ListPendingDeleteCrsAsync(env.User.Id));
    }

    [Fact]
    public async Task Invalid_signature_queues_a_negative_vote_without_deleting_content()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var messageId = await env.SeedMessageAsync(groupKey, env.User.NetworkIdShort, "bob's message");
        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, env.AliceNetworkId, messageId, env.User.NetworkIdShort, DateTime.UtcNow);
        var envelope = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);
        var json = JsonNode.Parse(envelope)!;
        json["signature"] = Convert.ToBase64String(new byte[64]);
        var tampered = Encoding.UTF8.GetBytes(json.ToJsonString());

        var accepted = await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, tampered, DateTime.UtcNow);

        Assert.False(accepted);
        Assert.NotNull(await env.Repo.GetLocalMessageAsync(env.User.Id, messageId.ToString("N")));
        var vote = Assert.Single(await env.Repo.ListPendingVotesAsync(env.User.Id));
        Assert.False(vote.Approve);
        Assert.Equal(crId.ToString("N"), vote.CrId);
    }

    [Fact]
    public async Task Valid_approve_member_envelope_queues_a_positive_vote()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeApproveMember(
            crId, groupId, env.AliceNetworkId, "newbie");
        var envelope = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);

        var accepted = await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, envelope, DateTime.UtcNow);

        Assert.True(accepted);
        var vote = Assert.Single(await env.Repo.ListPendingVotesAsync(env.User.Id));
        Assert.True(vote.Approve);
        Assert.Equal(crId.ToString("N"), vote.CrId);
    }

    [Fact]
    public async Task Policy_change_is_pending_until_the_accepted_action_is_applied()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.User.NetworkIdShort, env.AliceNetworkId);

        await env.Service.SetAttachmentPolicyAsync(new SetAttachmentPolicyRequest
        {
            GroupId = groupId,
            Policy = new GroupAttachmentPolicy
            {
                AllowPhoto = false,
                MaxPhotoBytes = 1024
            }
        });

        var before = await env.Service.GetAttachmentPolicyAsync(groupId);
        Assert.True(before.AllowPhoto);
        Assert.Equal(GroupAttachmentPolicy.DefaultMaxPhotoBytes, before.MaxPhotoBytes);
        var pending = Assert.Single(await env.Repo.ListPendingActionsAsync(env.User.Id));
        Assert.Equal(GroupCrChangeType.SetAttachmentPolicy, pending.ChangeType);
        Assert.Single(await env.Repo.ListOutboxesByChangeTypeAsync(
            env.User.Id, GroupCrChangeType.SetAttachmentPolicy));

        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, pending.ChangeType, pending.PayloadBlob));

        var after = await env.Service.GetAttachmentPolicyAsync(groupId);
        Assert.False(after.AllowPhoto);
        Assert.Equal(1024, after.MaxPhotoBytes);
    }

    [Fact]
    public async Task Ban_and_unban_do_not_change_membership_until_the_accepted_action_is_applied()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.User.NetworkIdShort, env.AliceNetworkId);

        await env.Service.BanMemberAsync(new BanMemberRequest
        {
            GroupId = groupId,
            TargetNetworkId = env.AliceNetworkId,
            Reason = BanReasonCode.Spam,
            Comment = "repeat"
        });

        var beforeBan = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.AliceNetworkId);
        Assert.NotNull(beforeBan);
        Assert.Equal((int)GroupMemberStatus.Active, beforeBan!.Status);
        var ban = Assert.Single(await env.Repo.ListPendingActionsAsync(env.User.Id));
        Assert.Equal(GroupCrChangeType.BanMember, ban.ChangeType);

        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, ban.ChangeType, ban.PayloadBlob));
        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, ban.ChangeType, ban.PayloadBlob));

        var banned = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.AliceNetworkId);
        Assert.NotNull(banned);
        Assert.Equal((int)GroupMemberStatus.Banned, banned!.Status);
        Assert.Equal((int)BanReasonCode.Spam, banned.BanReason);
        Assert.Equal("repeat", banned.BanComment);

        await env.Service.UnbanMemberAsync(new UnbanMemberRequest
        {
            GroupId = groupId,
            TargetNetworkId = env.AliceNetworkId
        });
        var stillBanned = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.AliceNetworkId);
        Assert.Equal((int)GroupMemberStatus.Banned, stillBanned!.Status);
        var unban = (await env.Repo.ListPendingActionsAsync(env.User.Id))
            .Single(p => p.ChangeType == GroupCrChangeType.UnbanMember);
        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, unban.ChangeType, unban.PayloadBlob));
        var unbanned = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.AliceNetworkId);
        Assert.Equal((int)GroupMemberStatus.Active, unbanned!.Status);
    }

    [Fact]
    public async Task Invite_records_pending_join_only_after_the_add_member_action_is_accepted()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.User.NetworkIdShort, env.AliceNetworkId);
        const string target = "newbie";

        await env.Service.InviteMembersAsync(new InviteMembersRequest
        {
            GroupId = groupId,
            TargetNetworkIds = [target]
        });

        Assert.Null(await env.Repo.GetMemberAsync(env.User.Id, groupKey, target));
        var pending = Assert.Single(await env.Repo.ListPendingActionsAsync(env.User.Id));
        Assert.Equal(GroupCrChangeType.AddMember, pending.ChangeType);

        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, pending.ChangeType, pending.PayloadBlob));
        var invited = await env.Repo.GetMemberAsync(env.User.Id, groupKey, target);
        Assert.NotNull(invited);
        Assert.Equal((int)GroupMemberStatus.PendingJoin, invited!.Status);
        Assert.Equal((int)GroupMemberRole.Member, invited.Role);
    }

    [Fact]
    public async Task Incoming_add_member_stays_pending_until_the_accepted_action_is_applied()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        const string target = "newbie";
        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeAddMember(
            crId, groupId, env.AliceNetworkId, target);
        var envelope = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);

        Assert.True(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, envelope, DateTime.UtcNow));

        Assert.Null(await env.Repo.GetMemberAsync(env.User.Id, groupKey, target));
        var pending = Assert.Single(await env.Repo.ListPendingActionsAsync(env.User.Id));
        Assert.Equal(GroupCrChangeType.AddMember, pending.ChangeType);
        var vote = Assert.Single(await env.Repo.ListPendingVotesAsync(env.User.Id));
        Assert.True(vote.Approve);
        Assert.Equal(crId.ToString("N"), vote.CrId);

        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, pending.ChangeType, pending.PayloadBlob));
        var invited = await env.Repo.GetMemberAsync(env.User.Id, groupKey, target);
        Assert.NotNull(invited);
        Assert.Equal((int)GroupMemberStatus.PendingJoin, invited!.Status);
    }

    [Fact]
    public async Task Incoming_approve_member_stays_pending_until_the_accepted_action_is_applied()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        const string target = "newbie";
        await env.Repo.UpsertMemberAsync(new GroupMemberEntity
        {
            UserId = env.User.Id,
            GroupId = groupKey,
            NetworkId = target,
            DisplayName = target,
            Role = (int)GroupMemberRole.Member,
            Status = (int)GroupMemberStatus.PendingJoin
        });
        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeApproveMember(
            crId, groupId, env.AliceNetworkId, target);
        var envelope = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);

        Assert.True(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, envelope, DateTime.UtcNow));

        var pendingMember = await env.Repo.GetMemberAsync(env.User.Id, groupKey, target);
        Assert.Equal((int)GroupMemberStatus.PendingJoin, pendingMember!.Status);
        var pending = Assert.Single(await env.Repo.ListPendingActionsAsync(env.User.Id));
        Assert.Equal(GroupCrChangeType.ApproveMember, pending.ChangeType);

        Assert.True(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, pending.ChangeType, pending.PayloadBlob));
        var active = await env.Repo.GetMemberAsync(env.User.Id, groupKey, target);
        Assert.Equal((int)GroupMemberStatus.Active, active!.Status);
    }

    [Fact]
    public async Task Admin_ban_cr_against_the_owner_queues_a_negative_vote_and_no_pending_action()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var malloryKeys = P2PCrypto.GenerateKeyPair();
        var malloryId = CompressedNetworkId
            .FromIdentityPublicKey(malloryKeys.PublicKey)
            .ToShortString();
        await env.Repo.UpsertMemberAsync(new GroupMemberEntity
        {
            UserId = env.User.Id,
            GroupId = groupKey,
            NetworkId = malloryId,
            DisplayName = "Mallory",
            Role = (int)GroupMemberRole.Admin,
            Status = (int)GroupMemberStatus.Active
        });
        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeBanMember(
            crId, groupId, malloryId, env.AliceNetworkId, BanReasonCode.Other);
        var envelope = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            malloryId, body, malloryKeys.PrivateKey, DateTime.UtcNow);

        Assert.False(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), malloryId, envelope, DateTime.UtcNow));

        Assert.Empty(await env.Repo.ListPendingActionsAsync(env.User.Id));
        var vote = Assert.Single(await env.Repo.ListPendingVotesAsync(env.User.Id));
        Assert.False(vote.Approve);
        var owner = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.AliceNetworkId);
        Assert.Equal((int)GroupMemberStatus.Active, owner!.Status);
    }

    [Fact]
    public async Task Accepted_action_is_not_applied_after_the_initiator_loses_the_required_role()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.User.NetworkIdShort, env.AliceNetworkId);
        await env.Service.BanMemberAsync(new BanMemberRequest
        {
            GroupId = groupId,
            TargetNetworkId = env.AliceNetworkId,
            Reason = BanReasonCode.Spam
        });
        var pending = Assert.Single(await env.Repo.ListPendingActionsAsync(env.User.Id));
        var actor = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.User.NetworkIdShort);
        actor!.Role = (int)GroupMemberRole.Member;
        await env.Repo.UpsertMemberAsync(actor);

        Assert.False(await env.Service.ApplyAcceptedGatedActionAsync(
            groupKey, pending.ChangeType, pending.PayloadBlob));
        var target = await env.Repo.GetMemberAsync(env.User.Id, groupKey, env.AliceNetworkId);
        Assert.Equal((int)GroupMemberStatus.Active, target!.Status);
    }

    [Fact]
    public async Task Invalid_signature_on_policy_cr_queues_negative_vote_without_pending_action()
    {
        var env = await TestEnvironment.CreateAsync();
        var groupId = Guid.NewGuid();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        await env.SeedGroupAsync(groupId, env.AliceNetworkId, env.User.NetworkIdShort);
        var crId = Guid.NewGuid();
        var body = GroupCrPayloadCodec.EncodeSetAttachmentPolicy(
            crId, groupId, env.AliceNetworkId, new GroupAttachmentPolicy { AllowPhoto = false });
        var envelope = GroupSignedEnvelopeCodec.Encode(
            GroupSignedEnvelopeCodec.KindChangeRequest, groupId, crId,
            env.AliceNetworkId, body, env.AlicePrivateKey, DateTime.UtcNow);
        var json = JsonNode.Parse(envelope)!;
        json["signature"] = Convert.ToBase64String(new byte[64]);
        var tampered = Encoding.UTF8.GetBytes(json.ToJsonString());

        Assert.False(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, tampered, DateTime.UtcNow));

        Assert.Empty(await env.Repo.ListPendingActionsAsync(env.User.Id));
        var vote = Assert.Single(await env.Repo.ListPendingVotesAsync(env.User.Id));
        Assert.False(vote.Approve);
        var policy = await env.Service.GetAttachmentPolicyAsync(groupId);
        Assert.True(policy.AllowPhoto);
    }

    [Fact]
    public void Quorum_action_expiry_uses_the_24_hour_window()
    {
        Assert.True(SqliteGroupService.IsQuorumActionExpired(
            DateTime.UtcNow.AddHours(-25).Ticks));
        Assert.False(SqliteGroupService.IsQuorumActionExpired(DateTime.UtcNow.AddHours(-1).Ticks));
    }

    private sealed class TestEnvironment
    {
        private TestEnvironment(
            AppDatabase db,
            GroupRepository repo,
            AuthService auth,
            SqliteGroupService service,
            IdentityPrivateKey alicePrivateKey,
            string aliceNetworkId)
        {
            Db = db;
            Repo = repo;
            Auth = auth;
            Service = service;
            AlicePrivateKey = alicePrivateKey;
            AliceNetworkId = aliceNetworkId;
        }

        public AppDatabase Db { get; }
        public GroupRepository Repo { get; }
        public AuthService Auth { get; }
        public SqliteGroupService Service { get; }
        public IdentityPrivateKey AlicePrivateKey { get; }
        public string AliceNetworkId { get; }
        public UserEntity User => Auth.CurrentUser!;

        public static async Task<TestEnvironment> CreateAsync()
        {
            var path = Path.Combine(
                Path.GetTempPath(),
                "torglink-trl107-" + Guid.NewGuid().ToString("N") + ".db3");
            var db = new AppDatabase(path, readPoolSize: 1);
            var repo = new GroupRepository(db);
            var auth = new AuthService(new MemoryUserAuthRepository(), new MemorySessionStorage());
            var registered = await auth.RegisterAsync("Bob", "test-password");
            Assert.True(registered.ok, registered.error);
            var service = new SqliteGroupService(repo, new StubMessengerServers(), auth);
            var aliceKeys = P2PCrypto.GenerateKeyPair();
            var aliceNetworkId = CompressedNetworkId
                .FromIdentityPublicKey(aliceKeys.PublicKey)
                .ToShortString();
            return new TestEnvironment(db, repo, auth, service, aliceKeys.PrivateKey, aliceNetworkId);
        }

        public async Task SeedGroupAsync(Guid groupId, string ownerNetworkId, string memberNetworkId)
        {
            var groupKey = GroupRepository.FormatGroupId(groupId);
            var now = DateTime.UtcNow.Ticks;
            await Repo.UpsertGroupWithMembersAsync(
                new GroupEntity
                {
                    GroupId = groupKey,
                    UserId = User.Id,
                    Name = "Test group",
                    OwnerNetworkId = ownerNetworkId,
                    CreatedUtcTicks = now,
                    UpdatedUtcTicks = now
                },
                [
                    new GroupMemberEntity
                    {
                        UserId = User.Id,
                        GroupId = groupKey,
                        NetworkId = ownerNetworkId,
                        DisplayName = "Alice",
                        Role = (int)GroupMemberRole.Owner,
                        Status = (int)GroupMemberStatus.Active
                    },
                    new GroupMemberEntity
                    {
                        UserId = User.Id,
                        GroupId = groupKey,
                        NetworkId = memberNetworkId,
                        DisplayName = "Bob",
                        Role = (int)GroupMemberRole.Member,
                        Status = (int)GroupMemberStatus.Active
                    }
                ]);
        }

        public async Task<Guid> SeedMessageAsync(string groupKey, string senderNetworkId, string text)
        {
            var messageId = Guid.NewGuid();
            await Repo.UpsertLocalMessageAsync(new GroupLocalMessageEntity
            {
                MessageId = messageId.ToString("N"),
                UserId = User.Id,
                GroupId = groupKey,
                Kind = (int)GroupLocalMessageKind.Text,
                SenderDisplayName = senderNetworkId == AliceNetworkId ? "Alice" : "Bob",
                SenderNetworkId = senderNetworkId,
                CreatedUtcTicks = DateTime.UtcNow.Ticks,
                Text = text,
                IsOutgoing = senderNetworkId == User.NetworkIdShort,
                DeliveryStatus = (int)GroupAggregateDeliveryStatus.Delivered,
                AttemptCount = 0,
                NextAttemptUtcTicks = 0,
                LastAttemptUtcTicks = 0,
                LastError = null
            });
            return messageId;
        }
    }

    private sealed class MemorySessionStorage : ISessionStorage
    {
        private readonly Dictionary<string, string> _map = new(StringComparer.Ordinal);

        public Task<string?> GetAsync(string key) =>
            Task.FromResult(_map.TryGetValue(key, out var value) ? value : null);

        public Task SetAsync(string key, string value)
        {
            _map[key] = value;
            return Task.CompletedTask;
        }

        public void Remove(string key) => _map.Remove(key);
    }

    private sealed class MemoryUserAuthRepository : IUserAuthRepository
    {
        private readonly List<UserEntity> _users = [];
        private int _nextId;

        public Task<UserEntity?> FindByNicknameAsync(string nickname, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u =>
                string.Equals(u.Nickname, nickname, StringComparison.OrdinalIgnoreCase)));

        public Task<UserEntity?> FindByIdAsync(int id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u => u.Id == id));

        public Task<UserEntity?> FindByNetworkIdShortAsync(
            string networkIdShort,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_users.FirstOrDefault(u =>
                string.Equals(u.NetworkIdShort, networkIdShort, StringComparison.Ordinal)));

        public Task InsertUserAsync(UserEntity user, CancellationToken cancellationToken = default)
        {
            user.Id = ++_nextId;
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task UpdateUserAsync(UserEntity user, CancellationToken cancellationToken = default)
        {
            var index = _users.FindIndex(u => u.Id == user.Id);
            if (index >= 0)
                _users[index] = user;
            return Task.CompletedTask;
        }
    }

    private sealed class StubMessengerServers : IMessengerServerRepository
    {
        public Task<IReadOnlyList<MessengerServerEntity>> ListByUserAsync(
            int userId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<MessengerServerEntity>>([]);

        public Task<MessengerServerEntity?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<MessengerServerEntity?>(null);

        public Task<MessengerServerEntity?> FindByUserAndBaseUrlAsync(
            int userId,
            string baseUrl,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<MessengerServerEntity?>(null);

        public Task<int> CountByUserAsync(int userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(0);

        public Task<MessengerServerEntity> InsertAsync(
            MessengerServerEntity entity,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(entity);

        public Task UpdateAsync(
            MessengerServerEntity entity,
            CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAsync(int id, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteAllByUserAsync(int userId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
