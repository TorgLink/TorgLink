using System;
using System.Collections.Generic;

namespace TorgLink.Groups;

public enum GroupMemberRole : byte
{
    Owner = 0,
    Admin = 1,
    Member = 2
}

public enum GroupMemberStatus : byte
{
    Active = 0,
    Banned = 1,
    PendingJoin = 2,
    Left = 3
}

/// <summary>UI-facing group summary. Not a second Actual State store — bind to CR engine later.</summary>
public sealed class GroupSummary
{
    public Guid GroupId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string OwnerNetworkId { get; set; } = "";
    public GroupMemberStatus MyStatus { get; set; }
    public GroupMemberRole? MyRole { get; set; }
    public bool IsPending => MyStatus == GroupMemberStatus.PendingJoin;
}

public sealed class GroupMemberView
{
    public string NetworkId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public GroupMemberRole Role { get; set; }
    public GroupMemberStatus Status { get; set; }
    public bool IsBot { get; set; }
    public BanReasonCode? BanReason { get; set; }
    public string? BanComment { get; set; }
}

public sealed class GroupAttachmentPolicy
{
    public const int DefaultMaxPhotoBytes = 100 * 1024;
    public const int DefaultMaxVideoBytes = 1 * 1024 * 1024;
    public const int DefaultMaxVoiceBytes = 90 * 1024; // 92_160 rounded plan default 90 KiB
    public const int DefaultMaxOtherBinaryBytes = 5 * 1024 * 1024;

    public bool AllowPhoto { get; set; } = true;
    public bool AllowVideo { get; set; } = true;
    public bool AllowVoice { get; set; } = true;
    public bool AllowOtherBinary { get; set; } = true;
    public int MaxPhotoBytes { get; set; } = DefaultMaxPhotoBytes;
    public int MaxVideoBytes { get; set; } = DefaultMaxVideoBytes;
    public int MaxVoiceBytes { get; set; } = DefaultMaxVoiceBytes;
    public int MaxOtherBinaryBytes { get; set; } = DefaultMaxOtherBinaryBytes;
}

public sealed class CreateGroupRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public sealed class JoinGroupRequest
{
    public Guid GroupId { get; set; }
}

public sealed class BanMemberRequest
{
    public Guid GroupId { get; set; }
    public string TargetNetworkId { get; set; } = "";
    public BanReasonCode Reason { get; set; }
    public string? Comment { get; set; }
}

public sealed class UnbanMemberRequest
{
    public Guid GroupId { get; set; }
    public string TargetNetworkId { get; set; } = "";
}

public sealed class SetAttachmentPolicyRequest
{
    public Guid GroupId { get; set; }
    public GroupAttachmentPolicy Policy { get; set; } = new();
}

/// <summary>
/// Aggregate delivery for group MSG/CR in UI (plan §2 №41): one receipt only — never N/M counters.
/// </summary>
public enum GroupAggregateDeliveryStatus : byte
{
    Pending = 0,
    Sent = 1,
    Delivered = 2,
    Failed = 3
}

public static class GroupDeliveryStatusUi
{
    public const string PendingGlyph = "\u23f3";
    public const string SentGlyph = "\u2713";
    public const string DeliveredGlyph = "\u2713\u2713";
    public const string FailedGlyph = "!";

    public static string Glyph(GroupAggregateDeliveryStatus status) => status switch
    {
        GroupAggregateDeliveryStatus.Pending => PendingGlyph,
        GroupAggregateDeliveryStatus.Sent => SentGlyph,
        GroupAggregateDeliveryStatus.Delivered => DeliveredGlyph,
        GroupAggregateDeliveryStatus.Failed => FailedGlyph,
        _ => SentGlyph
    };

    public static string LocalizationKey(GroupAggregateDeliveryStatus status) => status switch
    {
        GroupAggregateDeliveryStatus.Pending => "groups.delivery.pending",
        GroupAggregateDeliveryStatus.Sent => "groups.delivery.sent",
        GroupAggregateDeliveryStatus.Delivered => "groups.delivery.delivered",
        GroupAggregateDeliveryStatus.Failed => "groups.delivery.failed",
        _ => "groups.delivery.sent"
    };
}
