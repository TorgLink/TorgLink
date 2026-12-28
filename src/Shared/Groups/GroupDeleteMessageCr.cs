using System;

namespace TorgLink.Groups;

/// <summary>Payload of the DeleteMessage ChangeRequest (TRL-107). It never carries message content.</summary>
public sealed class GroupDeleteMessageCr
{
    public Guid CrId { get; init; }

    public Guid GroupId { get; init; }

    public string InitiatorNetworkId { get; init; } = "";

    public Guid TargetMessageId { get; init; }

    public string? TargetAuthorNetworkId { get; init; }

    public DateTime CreatedUtc { get; init; }

    public string InitiatorPublicKeyJson { get; init; } = "";

    public string SignatureBase64 { get; init; } = "";
}
