using System;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using ShortP2P.Transport;
using ShortP2P.Transport.Abstractions;

namespace TorgLink.Groups;

/// <summary>Default <see cref="IGroupInviteWireSender"/> using chat route + UDP invite port.</summary>
public sealed class GroupInviteWireSender : IGroupInviteWireSender
{
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly IUdpTransportFactory _udpFactory;
    private readonly Func<TransportAddress, ITransport?>? _resolveOutbound;

    public GroupInviteWireSender(
        AuthService auth,
        ChatRepository chats,
        IUdpTransportFactory udpFactory,
        Func<TransportAddress, ITransport?>? resolveOutbound = null)
    {
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _chats = chats ?? throw new ArgumentNullException(nameof(chats));
        _udpFactory = udpFactory ?? throw new ArgumentNullException(nameof(udpFactory));
        _resolveOutbound = resolveOutbound;
    }

    public async Task SendAsync(byte[] frame, string targetNetworkIdShort, CancellationToken ct = default)
    {
        if (frame == null || frame.Length == 0)
            throw new ArgumentException("Frame is required.", nameof(frame));
        var user = _auth.CurrentUser ?? throw new InvalidOperationException("Not signed in.");
        var target = (targetNetworkIdShort ?? "").Trim();
        if (target.Length == 0)
            throw new ArgumentException("Target NetworkId is required.", nameof(targetNetworkIdShort));

        var chat = await _chats.FindChatByPeerNetworkIdAsync(user.Id, target).ConfigureAwait(false)
                   ?? throw new InvalidOperationException("Invite target must be a known contact.");

        await GroupInviteSender.SendToChatAsync(
                chat,
                frame,
                _udpFactory,
                _resolveOutbound,
                ct)
            .ConfigureAwait(false);
    }
}
