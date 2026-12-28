using System;

namespace TorgLink.Groups;

/// <summary>Common signed envelope for experimental group MSG and CR bodies (TRL-108).</summary>
public sealed class GroupSignedEnvelope
{
    public byte Version { get; init; }

    /// <summary>Msg or Cr.</summary>
    public string Kind { get; init; } = "";

    public Guid GroupId { get; init; }

    /// <summary>Message id for Msg, CR id for Cr.</summary>
    public Guid SubjectId { get; init; }

    public string SenderNetworkId { get; init; } = "";

    public DateTime CreatedUtc { get; init; }

    public string SenderPublicKeyJson { get; init; } = "";

    public string SignatureBase64 { get; init; } = "";

    public byte[] Body { get; init; } = [];
}
