namespace TorgLink.Groups;

/// <summary>Client gate before sending a group attachment (TRL-97).</summary>
public enum GroupAttachmentSendDecision
{
    /// <summary>Type allowed and payload already within max size.</summary>
    Allowed = 0,

    /// <summary>Type disabled by group policy — refuse send, no compress dialog.</summary>
    TypeDisabled = 1,

    /// <summary>Type allowed but payload exceeds max — offer auto compress-to-fit.</summary>
    OfferAutoCompress = 2
}
