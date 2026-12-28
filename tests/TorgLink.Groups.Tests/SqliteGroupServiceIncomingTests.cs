using System.Text;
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
        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, env.AliceNetworkId, messageId, env.AliceNetworkId, env.AlicePrivateKey, DateTime.UtcNow);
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
        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId, groupId, env.AliceNetworkId, messageId, env.User.NetworkIdShort, env.AlicePrivateKey, DateTime.UtcNow);
        Assert.True(GroupCrPayloadCodec.TryReadDeleteMessage(payload, out var cr));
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
        var payload = Encoding.UTF8.GetBytes($"GLMSG|{groupKey}|0||hello from alice");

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
        var crPayload = GroupCrPayloadCodec.EncodeDeleteMessage(
            Guid.NewGuid(), groupId, env.AliceNetworkId, messageId, env.AliceNetworkId, env.AlicePrivateKey, DateTime.UtcNow);

        Assert.True(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, Guid.NewGuid().ToString("N"), env.AliceNetworkId, crPayload, DateTime.UtcNow));
        Assert.Single(await env.Repo.ListPendingDeleteCrsAsync(env.User.Id));

        var addPayload = Encoding.UTF8.GetBytes($"GLMSG|{groupKey}|0||late content");
        Assert.True(await env.Service.ReceiveIncomingGroupPayloadAsync(
            groupKey, messageId.ToString("N"), env.AliceNetworkId, addPayload, DateTime.UtcNow));

        Assert.Null(await env.Repo.GetLocalMessageAsync(env.User.Id, messageId.ToString("N")));
        Assert.True(await env.Repo.IsMessageDeletedAsync(env.User.Id, groupKey, messageId.ToString("N")));
        Assert.Empty(await env.Repo.ListPendingDeleteCrsAsync(env.User.Id));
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
