namespace TorgLink.Groups;

public sealed class GroupAttachmentPolicy
{
    // Locked plan defaults (§2 №17 / §6.3a): KiB = 1024, MiB = 1024².
    public const int DefaultMaxPhotoBytes = 100 * 1024;              // 100 KiB
    public const int DefaultMaxVideoBytes = 1 * 1024 * 1024;         // 1 MiB
    public const int DefaultMaxVoiceBytes = 90 * 1024;               // 90 KiB (1 min economy OGG)
    public const int DefaultMaxOtherBinaryBytes = 5 * 1024 * 1024;   // 5 MiB

    public bool AllowPhoto { get; set; } = true;
    public bool AllowVideo { get; set; } = true;
    public bool AllowVoice { get; set; } = true;
    public bool AllowOtherBinary { get; set; } = true;
    public int MaxPhotoBytes { get; set; } = DefaultMaxPhotoBytes;
    public int MaxVideoBytes { get; set; } = DefaultMaxVideoBytes;
    public int MaxVoiceBytes { get; set; } = DefaultMaxVoiceBytes;
    public int MaxOtherBinaryBytes { get; set; } = DefaultMaxOtherBinaryBytes;
}
