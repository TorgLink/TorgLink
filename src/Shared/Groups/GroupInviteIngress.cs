using System;
using ShortP2P.Client.Services;

namespace TorgLink.Groups;

/// <summary>
/// Host-agnostic ingress for validated GroupInvite events.
/// MAUI forwards <see cref="UserP2pRuntime.IncomingGroupInvite"/> here; WinForms can subscribe without P2P runtime.
/// </summary>
public sealed class GroupInviteIngress
{
    public event EventHandler<GroupInviteReceivedEventArgs>? Incoming;

    public void Raise(GroupInviteReceivedEventArgs args)
    {
        if (args == null)
            return;
        try
        {
            Incoming?.Invoke(this, args);
        }
        catch
        {
            // subscribers must not break transport
        }
    }
}
