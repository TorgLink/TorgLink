namespace TorgLink.Groups;

/// <summary>Closed ban reason list for CR BanMember (plan §4.3). New bans require 1–15.</summary>
public enum BanReasonCode : byte
{
    Unspecified = 0,
    Misconduct = 1,
    Insult = 2,
    Profanity = 3,
    Scam = 4,
    Pornography = 5,
    Violence = 6,
    Spam = 7,
    Ads = 8,
    Harassment = 9,
    Impersonation = 10,
    Privacy = 11,
    Illegal = 12,
    Compromised = 13,
    MeshAbuse = 14,
    Other = 15
}

public static class BanReasonCatalog
{
    public const int CommentMaxChars = 30;

    public static string LocalizationKey(BanReasonCode code) => code switch
    {
        BanReasonCode.Unspecified => "groups.ban.reason.unspecified",
        BanReasonCode.Misconduct => "groups.ban.reason.misconduct",
        BanReasonCode.Insult => "groups.ban.reason.insult",
        BanReasonCode.Profanity => "groups.ban.reason.profanity",
        BanReasonCode.Scam => "groups.ban.reason.scam",
        BanReasonCode.Pornography => "groups.ban.reason.pornography",
        BanReasonCode.Violence => "groups.ban.reason.violence",
        BanReasonCode.Spam => "groups.ban.reason.spam",
        BanReasonCode.Ads => "groups.ban.reason.ads",
        BanReasonCode.Harassment => "groups.ban.reason.harassment",
        BanReasonCode.Impersonation => "groups.ban.reason.impersonation",
        BanReasonCode.Privacy => "groups.ban.reason.privacy",
        BanReasonCode.Illegal => "groups.ban.reason.illegal",
        BanReasonCode.Compromised => "groups.ban.reason.compromised",
        BanReasonCode.MeshAbuse => "groups.ban.reason.mesh_abuse",
        _ => "groups.ban.reason.other"
    };

    /// <summary>Selectable codes for a new ban (1–15). Unspecified is display-only for legacy frames.</summary>
    public static BanReasonCode[] SelectableCodes { get; } = new[]
    {
        BanReasonCode.Misconduct,
        BanReasonCode.Insult,
        BanReasonCode.Profanity,
        BanReasonCode.Scam,
        BanReasonCode.Pornography,
        BanReasonCode.Violence,
        BanReasonCode.Spam,
        BanReasonCode.Ads,
        BanReasonCode.Harassment,
        BanReasonCode.Impersonation,
        BanReasonCode.Privacy,
        BanReasonCode.Illegal,
        BanReasonCode.Compromised,
        BanReasonCode.MeshAbuse,
        BanReasonCode.Other
    };

    public static bool IsValidForNewBan(BanReasonCode code) =>
        code >= BanReasonCode.Misconduct && code <= BanReasonCode.Other;

    public static string ClampComment(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
            return "";
        var t = comment.Trim();
        return t.Length <= CommentMaxChars ? t : t.Substring(0, CommentMaxChars);
    }
}
