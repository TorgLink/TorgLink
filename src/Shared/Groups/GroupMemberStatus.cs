namespace TorgLink.Groups;

public enum GroupMemberStatus : byte
{
    Active = 0,
    Banned = 1,
    PendingJoin = 2,
    Left = 3
}
