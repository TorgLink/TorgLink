namespace TorgLink.Groups;

/// <summary>One attachment-policy line for Group Info (kind localization key + allow + max bytes).</summary>
public sealed class GroupAttachmentPolicyInfoRow
{
    public GroupAttachmentPolicyInfoRow(string kindLocalizationKey, bool allowed, int maxBytes)
    {
        KindLocalizationKey = kindLocalizationKey;
        Allowed = allowed;
        MaxBytes = maxBytes;
    }

    public string KindLocalizationKey { get; }
    public bool Allowed { get; }
    public int MaxBytes { get; }
}
