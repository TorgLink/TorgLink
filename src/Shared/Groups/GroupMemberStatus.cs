namespace TorgLink.Groups;

public enum GroupMemberStatus : byte
{
    Active = 0,
    Banned = 1,
    PendingJoin = 2,
    Left = 3,
    /// <summary>Join request was declined; chat stays listed but must not open.</summary>
    Rejected = 4,
    /// <summary>Incoming GroupInvite card; Accept → PendingJoin, Decline → dismiss locally.</summary>
    IncomingInvite = 5
}
