using System;
using System.Collections.Generic;

namespace TorgLink.Groups;

public sealed class InviteMembersRequest
{
    public Guid GroupId { get; set; }
    public IReadOnlyList<string> TargetNetworkIds { get; set; } = [];
}
