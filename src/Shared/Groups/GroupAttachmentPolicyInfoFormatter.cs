using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TorgLink.Groups;

/// <summary>
/// Formats group attachment policy for Group Info screens (read-only summary).
/// Localization keys are resolved by the caller.
/// </summary>
public static class GroupAttachmentPolicyInfoFormatter
{
    public static string FormatSummary(
        GroupAttachmentPolicy policy,
        Func<string, string> getString,
        Func<string, object[], string> getStringFormat)
    {
        if (policy == null)
            throw new ArgumentNullException(nameof(policy));
        if (getString == null)
            throw new ArgumentNullException(nameof(getString));
        if (getStringFormat == null)
            throw new ArgumentNullException(nameof(getStringFormat));

        var sb = new StringBuilder();
        sb.AppendLine(getString("groups.info.attachments"));
        AppendLine(sb, getString, getStringFormat, "groups.policy.photo", policy.AllowPhoto, policy.MaxPhotoBytes);
        AppendLine(sb, getString, getStringFormat, "groups.policy.video", policy.AllowVideo, policy.MaxVideoBytes);
        AppendLine(sb, getString, getStringFormat, "groups.policy.voice", policy.AllowVoice, policy.MaxVoiceBytes);
        AppendLine(sb, getString, getStringFormat, "groups.policy.other", policy.AllowOtherBinary, policy.MaxOtherBinaryBytes);
        return sb.ToString().TrimEnd();
    }

    public static string FormatSize(int bytes)
    {
        if (bytes < 0)
            bytes = 0;

        const int kib = 1024;
        const int mib = 1024 * 1024;
        if (bytes >= mib && bytes % mib == 0)
            return (bytes / mib).ToString(CultureInfo.InvariantCulture) + " MiB";
        if (bytes >= kib && bytes % kib == 0)
            return (bytes / kib).ToString(CultureInfo.InvariantCulture) + " KiB";
        if (bytes >= mib)
            return (bytes / (double)mib).ToString("0.##", CultureInfo.InvariantCulture) + " MiB";
        if (bytes >= kib)
            return (bytes / (double)kib).ToString("0.##", CultureInfo.InvariantCulture) + " KiB";
        return bytes.ToString(CultureInfo.InvariantCulture) + " B";
    }

    private static void AppendLine(
        StringBuilder sb,
        Func<string, string> getString,
        Func<string, object[], string> getStringFormat,
        string kindKey,
        bool allowed,
        int maxBytes)
    {
        var kind = getString(kindKey);
        if (!allowed)
        {
            sb.AppendLine(getStringFormat("groups.policy.info_line_off", [kind]));
            return;
        }

        sb.AppendLine(getStringFormat("groups.policy.info_line_on", [kind, FormatSize(maxBytes)]));
    }

    /// <summary>Ordered rows for richer UI bindings.</summary>
    public static IReadOnlyList<GroupAttachmentPolicyInfoRow> GetRows(GroupAttachmentPolicy policy)
    {
        if (policy == null)
            throw new ArgumentNullException(nameof(policy));
        return
        [
            new GroupAttachmentPolicyInfoRow("groups.policy.photo", policy.AllowPhoto, policy.MaxPhotoBytes),
            new GroupAttachmentPolicyInfoRow("groups.policy.video", policy.AllowVideo, policy.MaxVideoBytes),
            new GroupAttachmentPolicyInfoRow("groups.policy.voice", policy.AllowVoice, policy.MaxVoiceBytes),
            new GroupAttachmentPolicyInfoRow("groups.policy.other", policy.AllowOtherBinary, policy.MaxOtherBinaryBytes)
        ];
    }
}
