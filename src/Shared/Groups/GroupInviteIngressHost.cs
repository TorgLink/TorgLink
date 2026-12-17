using System;
using ShortP2P.Client.Services;

namespace TorgLink.Groups;

/// <summary>
/// Keeps GroupInvite → ingress wiring alive for the process lifetime (TRL-102).
/// Must not depend on ChatsPage Appearing/Disappearing.
/// </summary>
public sealed class GroupInviteIngressHost
{
    private readonly UserP2pRuntime _p2p;
    private readonly GroupInviteIngress _ingress;
    private bool _hooked;

    public GroupInviteIngressHost(UserP2pRuntime p2p, GroupInviteIngress ingress)
    {
        _p2p = p2p ?? throw new ArgumentNullException(nameof(p2p));
        _ingress = ingress ?? throw new ArgumentNullException(nameof(ingress));
    }

    public void Start()
    {
        if (_hooked)
            return;
        _p2p.IncomingGroupInvite -= OnIncoming;
        _p2p.IncomingGroupInvite += OnIncoming;
        _hooked = true;
    }

    public void Stop()
    {
        if (!_hooked)
            return;
        _p2p.IncomingGroupInvite -= OnIncoming;
        _hooked = false;
    }

    private void OnIncoming(object? sender, GroupInviteReceivedEventArgs e) =>
        _ingress.Raise(e);
}
