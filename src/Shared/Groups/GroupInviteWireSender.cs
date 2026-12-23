using System;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using ShortP2P.Transport;
using ShortP2P.Transport.Abstractions;

namespace TorgLink.Groups;

/// <summary>
/// Delivers GroupInvite (0x34) over UDP invite port and/or messenger-server opaque put.
/// Succeeds when at least one path works.
/// </summary>
public sealed class GroupInviteWireSender : IGroupInviteWireSender
{
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly IUdpTransportFactory _udpFactory;
    private readonly MessengerServerSyncService? _messengerServers;
    private readonly Func<TransportAddress, ITransport?>? _resolveOutbound;

    public GroupInviteWireSender(
        AuthService auth,
        ChatRepository chats,
        IUdpTransportFactory udpFactory,
        MessengerServerSyncService? messengerServers = null,
        Func<TransportAddress, ITransport?>? resolveOutbound = null)
    {
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _chats = chats ?? throw new ArgumentNullException(nameof(chats));
        _udpFactory = udpFactory ?? throw new ArgumentNullException(nameof(udpFactory));
        _messengerServers = messengerServers;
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

        var udpOk = false;
        try
        {
            udpOk = await GroupInviteSender.TrySendToChatAsync(
                    chat,
                    frame,
                    _udpFactory,
                    _resolveOutbound,
                    ct)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // UDP path failed; still try messenger server.
            udpOk = false;
        }

        var serverAttempted = false;
        var serverOk = false;
        string? serverError = null;
        if (_messengerServers != null)
        {
            serverAttempted = true;
            try
            {
                var messageId = await _messengerServers.TryDeliverWireAsync(chat, user, frame, ct)
                    .ConfigureAwait(false);
                serverOk = !string.IsNullOrWhiteSpace(messageId);
                if (!serverOk)
                    serverError = "messenger server did not accept the invite (rate limit, offline peer, or send failed).";
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                serverOk = false;
                serverError = ex.Message;
            }
        }

        if (udpOk || serverOk)
            return;

        if (!udpOk && serverAttempted)
            throw new InvalidOperationException(
                "Group invite not delivered: peer has no usable IP; server path failed"
                + (string.IsNullOrWhiteSpace(serverError) ? "." : ": " + serverError));

        throw new InvalidOperationException(
            "No delivery path for group invite: peer has no usable IP and no messenger server sync.");
    }
}
