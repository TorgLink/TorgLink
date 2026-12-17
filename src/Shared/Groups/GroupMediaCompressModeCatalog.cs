using System;
using System.Collections.Generic;
using System.Globalization;

namespace TorgLink.Groups;

/// <summary>
/// YouTube-style discrete quality ladder for group compress-to-fit dialogs.
/// Estimates: duration × (video + audio) bitrate + container overhead.
/// </summary>
public static class GroupMediaCompressModeCatalog
{
    /// <summary>
    /// Legacy kilobit/megabit: 1 kbit = 1024 bit, 1 Mbit = 1024² bit (not SI 1000).
    /// </summary>
    private const int BitsPerLegacyKilobit = 1024;

    private const int BitsPerLegacyMegabit = 1024 * 1024;

    /// <summary>AAC-ish audio for size estimates and Windows transcode profiles (24 legacy kbit/s).</summary>
    public const int DefaultAudioBitrateBps = 24 * BitsPerLegacyKilobit;

    /// <summary>~8% container / mux overhead on top of elementary streams.</summary>
    private const double ContainerOverheadFactor = 1.08;

    private static readonly StepDef[] VideoSteps =
    [
        new("720p", 1280, 720, (int)(2.5 * BitsPerLegacyMegabit)),
        new("480p", 854, 480, 1 * BitsPerLegacyMegabit),
        new("360p", 640, 360, (int)(0.7 * BitsPerLegacyMegabit)),
        new("240p", 432, 240, (int)(0.4 * BitsPerLegacyMegabit)),
        new("144p", 256, 144, (int)(0.1 * BitsPerLegacyMegabit))
    ];

    private static readonly StepDef[] PhotoSteps =
    [
        new("720p", 1280, 720, 0),
        new("480p", 854, 480, 0),
        new("360p", 640, 360, 0),
        new("240p", 432, 240, 0),
        new("144p", 256, 144, 0)
    ];

    /// <summary>Speech Opus ladder (highest quality first): 24 / 12 / 8 / 6 legacy kbit/s.</summary>
    private static readonly int[] VoiceBitratesBps =
    [
        24 * BitsPerLegacyKilobit,
        12 * BitsPerLegacyKilobit,
        8 * BitsPerLegacyKilobit,
        6 * BitsPerLegacyKilobit
    ];

    /// <summary>
    /// Extra speech steps below the main ladder when even 6 legacy kbit/s exceeds the group limit
    /// (highest first): 5 / 4 / 3 / 2 legacy kbit/s.
    /// </summary>
    private static readonly int[] VoiceBelowLadderBitratesBps =
    [
        5 * BitsPerLegacyKilobit,
        4 * BitsPerLegacyKilobit,
        3 * BitsPerLegacyKilobit,
        2 * BitsPerLegacyKilobit
    ];

    public static IReadOnlyList<GroupMediaCompressMode> BuildFittingModes(
        GroupAttachmentKind kind,
        int sourceBytes,
        int maxBytes,
        double? durationSeconds)
    {
        if (maxBytes < 1024)
            return Array.Empty<GroupMediaCompressMode>();

        return kind switch
        {
            GroupAttachmentKind.Photo => BuildPhotoModes(sourceBytes, maxBytes),
            GroupAttachmentKind.Video => BuildVideoModes(sourceBytes, maxBytes, durationSeconds),
            GroupAttachmentKind.Voice => BuildVoiceModes(sourceBytes, maxBytes, durationSeconds),
            _ => Array.Empty<GroupMediaCompressMode>()
        };
    }

    /// <summary>Formats bits/s using legacy kilobit/megabit (÷1024 / ÷1024²).</summary>
    public static string FormatBitrateMbps(int bitrateBps)
    {
        var mbit = bitrateBps / (double)BitsPerLegacyMegabit;
        if (mbit >= 0.1)
            return mbit.ToString("0.#", CultureInfo.InvariantCulture) + " Mbit/s";
        var kbit = bitrateBps / (double)BitsPerLegacyKilobit;
        return kbit.ToString("0.#", CultureInfo.InvariantCulture) + " kbit/s";
    }

    private static string FormatVoiceQualityLabel(int bitrateBps)
    {
        var kbit = bitrateBps / (double)BitsPerLegacyKilobit;
        return kbit.ToString("0.#", CultureInfo.InvariantCulture) + " kbit/s";
    }

    public static int EstimateVideoBytes(double durationSeconds, int videoBitrateBps, int audioBitrateBps)
    {
        if (durationSeconds <= 0)
            durationSeconds = 1;
        var raw = durationSeconds * (videoBitrateBps + audioBitrateBps) / 8.0;
        var withOverhead = raw * ContainerOverheadFactor;
        if (withOverhead > int.MaxValue)
            return int.MaxValue;
        return Math.Max(1, (int)Math.Ceiling(withOverhead));
    }

    public static int EstimateVoiceBytes(double durationSeconds, int audioBitrateBps)
    {
        if (durationSeconds <= 0)
            durationSeconds = 1;
        var raw = durationSeconds * audioBitrateBps / 8.0;
        var withOverhead = raw * ContainerOverheadFactor;
        if (withOverhead > int.MaxValue)
            return int.MaxValue;
        return Math.Max(1, (int)Math.Ceiling(withOverhead));
    }

    private static IReadOnlyList<GroupMediaCompressMode> BuildVoiceModes(
        int sourceBytes,
        int maxBytes,
        double? durationSeconds)
    {
        var duration = ResolveVoiceDurationSeconds(sourceBytes, durationSeconds);
        var list = new List<GroupMediaCompressMode>(VoiceBitratesBps.Length + 2);

        foreach (var bitrate in VoiceBitratesBps)
        {
            var estimated = EstimateVoiceBytes(duration, bitrate);
            if (estimated > maxBytes)
                continue;

            list.Add(new GroupMediaCompressMode
            {
                Id = "a-" + bitrate,
                QualityLabel = FormatVoiceQualityLabel(bitrate),
                Width = 0,
                Height = 0,
                VideoBitrateBps = 0,
                AudioBitrateBps = bitrate,
                EstimatedBytes = estimated,
                TargetMaxBytes = maxBytes,
                Kind = GroupAttachmentKind.Voice,
                IsBelow144 = false
            });
        }

        if (list.Count == 0)
        {
            foreach (var bitrate in VoiceBelowLadderBitratesBps)
            {
                var estimated = EstimateVoiceBytes(duration, bitrate);
                if (estimated > maxBytes)
                    continue;

                list.Add(new GroupMediaCompressMode
                {
                    Id = "a-below-" + bitrate,
                    QualityLabel = FormatVoiceQualityLabel(bitrate),
                    Width = 0,
                    Height = 0,
                    VideoBitrateBps = 0,
                    AudioBitrateBps = bitrate,
                    EstimatedBytes = estimated,
                    TargetMaxBytes = maxBytes,
                    Kind = GroupAttachmentKind.Voice,
                    IsBelow144 = true
                });
                break;
            }
        }

        list.Sort((a, b) => b.AudioBitrateBps.CompareTo(a.AudioBitrateBps));
        return list;
    }

    private static double ResolveVoiceDurationSeconds(int sourceBytes, double? durationSeconds)
    {
        if (durationSeconds is > 0.05)
            return durationSeconds.Value;

        // Fallback: assume ~12 legacy kbit/s Opus so duration ≈ size*8/bitrate.
        var assumedSourceBps = 12 * BitsPerLegacyKilobit;
        var approx = sourceBytes * 8.0 / assumedSourceBps;
        return Math.Max(1.0, approx);
    }

    private static IReadOnlyList<GroupMediaCompressMode> BuildVideoModes(
        int sourceBytes,
        int maxBytes,
        double? durationSeconds)
    {
        var duration = ResolveDurationSeconds(sourceBytes, durationSeconds);
        var list = new List<GroupMediaCompressMode>(VideoSteps.Length + 4);

        foreach (var step in VideoSteps)
        {
            var estimated = EstimateVideoBytes(duration, step.VideoBitrateBps, DefaultAudioBitrateBps);
            if (estimated > maxBytes)
                continue;

            list.Add(new GroupMediaCompressMode
            {
                Id = "v-" + step.Label,
                QualityLabel = step.Label,
                Width = step.Width,
                Height = step.Height,
                VideoBitrateBps = step.VideoBitrateBps,
                AudioBitrateBps = DefaultAudioBitrateBps,
                EstimatedBytes = estimated,
                TargetMaxBytes = maxBytes,
                Kind = GroupAttachmentKind.Video,
                IsBelow144 = false
            });
        }

        if (list.Count == 0)
            AddBelow144VideoModes(list, duration, maxBytes);

        // Highest quality that still fits first.
        list.Sort((a, b) => b.VideoBitrateBps.CompareTo(a.VideoBitrateBps));
        return list;
    }

    private static void AddBelow144VideoModes(List<GroupMediaCompressMode> list, double duration, int maxBytes)
    {
        // Step down from 144p bitrate until the estimate fits (or give up).
        var bitrate = 100_000;
        var width = 256;
        var height = 144;
        for (var i = 0; i < 8; i++)
        {
            bitrate = Math.Max(32_000, bitrate / 2);
            if (i >= 2)
            {
                width = Math.Max(160, width * 3 / 4);
                height = Math.Max(90, height * 3 / 4);
                // H.264-friendly-ish alignment
                width -= width % 16;
                height -= height % 16;
                if (width < 160)
                    width = 160;
                if (height < 90)
                    height = 90;
            }

            var estimated = EstimateVideoBytes(duration, bitrate, DefaultAudioBitrateBps);
            if (estimated > maxBytes)
                continue;

            list.Add(new GroupMediaCompressMode
            {
                Id = "v-below144-" + bitrate,
                QualityLabel = "below144",
                Width = width,
                Height = height,
                VideoBitrateBps = bitrate,
                AudioBitrateBps = DefaultAudioBitrateBps,
                EstimatedBytes = estimated,
                TargetMaxBytes = maxBytes,
                Kind = GroupAttachmentKind.Video,
                IsBelow144 = true
            });
            return;
        }
    }

    private static IReadOnlyList<GroupMediaCompressMode> BuildPhotoModes(int sourceBytes, int maxBytes)
    {
        var list = new List<GroupMediaCompressMode>(PhotoSteps.Length + 2);
        // Map each quality to a JPEG budget: higher step gets a larger slice of the group max.
        var budgets = new[] { 1.0, 0.75, 0.55, 0.40, 0.28 };
        for (var i = 0; i < PhotoSteps.Length; i++)
        {
            var step = PhotoSteps[i];
            var budget = Math.Max(4096, Math.Min(maxBytes, (int)(maxBytes * budgets[i])));
            // Skip steps whose budget is not meaningfully below the source when source already huge —
            // still show all that fit under maxBytes.
            if (budget > maxBytes)
                continue;

            list.Add(new GroupMediaCompressMode
            {
                Id = "p-" + step.Label,
                QualityLabel = step.Label,
                Width = step.Width,
                Height = step.Height,
                VideoBitrateBps = 0,
                AudioBitrateBps = 0,
                EstimatedBytes = budget,
                TargetMaxBytes = budget,
                Kind = GroupAttachmentKind.Photo,
                IsBelow144 = false
            });
        }

        if (list.Count == 0 || list[^1].TargetMaxBytes > maxBytes)
        {
            // below-144 photo: tightest fit to group max
            list.Add(new GroupMediaCompressMode
            {
                Id = "p-below144",
                QualityLabel = "below144",
                Width = 160,
                Height = 90,
                VideoBitrateBps = 0,
                AudioBitrateBps = 0,
                EstimatedBytes = maxBytes,
                TargetMaxBytes = maxBytes,
                Kind = GroupAttachmentKind.Photo,
                IsBelow144 = true
            });
        }

        // Prefer larger budgets first (better quality within limit).
        list.Sort((a, b) => b.TargetMaxBytes.CompareTo(a.TargetMaxBytes));
        // Deduplicate identical budgets keeping the highest label already sorted.
        var deduped = new List<GroupMediaCompressMode>(list.Count);
        var seen = new HashSet<int>();
        foreach (var m in list)
        {
            if (!seen.Add(m.TargetMaxBytes))
                continue;
            if (m.TargetMaxBytes > maxBytes)
                continue;
            deduped.Add(m);
        }

        _ = sourceBytes;
        return deduped;
    }

    private static double ResolveDurationSeconds(int sourceBytes, double? durationSeconds)
    {
        if (durationSeconds is > 0.05)
            return durationSeconds.Value;

        // Fallback: assume ~1 Mbps source encoding so duration ≈ size*8/bitrate.
        const int assumedSourceBps = 1_000_000;
        var approx = sourceBytes * 8.0 / assumedSourceBps;
        return Math.Max(1.0, approx);
    }

    private readonly struct StepDef(string label, int width, int height, int videoBitrateBps)
    {
        public string Label { get; } = label;
        public int Width { get; } = width;
        public int Height { get; } = height;
        public int VideoBitrateBps { get; } = videoBitrateBps;
    }
}
