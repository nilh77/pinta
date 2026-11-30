using Pinta.Modules.Jobs.Contracts;

namespace Pinta.Modules.Jobs.Domain;

/// <summary>The two moments the protocol is signed (P2.3): before starting and at delivery.</summary>
public enum ProtocolStage
{
    Start,
    Delivery,
}

/// <summary>
/// The accepted offer's immutable PDF and its two signed receipts (P2.3). The unprefixed receipt columns are the
/// delivery signature; the <c>Start*</c> ones, the start signature.
/// </summary>
public sealed class JobProtocol
{
    public Guid JobId { get; init; }
    public Guid PainterId { get; init; }
    public required string JobCode { get; init; }
    public required byte[] Pdf { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
    public DateTimeOffset? ReceivedAt { get; private set; }
    public Guid? ReceivedByUserId { get; private set; }
    public string? ReceivedBy { get; private set; }
    public Guid[] FileIds { get; private set; } = [];
    public DateTimeOffset? StartReceivedAt { get; private set; }
    public Guid? StartReceivedByUserId { get; private set; }
    public string? StartReceivedBy { get; private set; }
    public Guid[] StartFileIds { get; private set; } = [];
    public uint Version { get; private set; }

    public DateTimeOffset? ReceivedAtFor(ProtocolStage stage) => stage == ProtocolStage.Start ? StartReceivedAt : ReceivedAt;

    public string? ReceivedByFor(ProtocolStage stage) => stage == ProtocolStage.Start ? StartReceivedBy : ReceivedBy;

    public Guid[] FileIdsFor(ProtocolStage stage) => stage == ProtocolStage.Start ? StartFileIds : FileIds;

    public void RecordReceipt(ProtocolStage stage, Guid userId, string name, DateTimeOffset receivedAt, Guid[] fileIds)
    {
        if (stage == ProtocolStage.Start)
        {
            StartReceivedByUserId = userId;
            StartReceivedBy = name;
            StartReceivedAt = receivedAt;
            StartFileIds = fileIds;
            return;
        }

        ReceivedByUserId = userId;
        ReceivedBy = name;
        ReceivedAt = receivedAt;
        FileIds = fileIds;
    }
}

/// <summary>When each signature can be recorded and when it counts as missing: one rule for the painter, admin and notices.</summary>
public static class ProtocolRules
{
    /// <summary>The start signature is due once the job is under way; the delivery one once it is finished.</summary>
    public static readonly JobStatus[] StartDue = [JobStatus.InProgress, JobStatus.Finished, JobStatus.Closed];

    public static readonly JobStatus[] DeliveryDue = [JobStatus.Finished, JobStatus.Closed];

    /// <summary>The start is signed before work begins; the delivery, on the last day, before or after marking it finished.</summary>
    public static bool CanReceive(ProtocolStage stage, JobStatus status) => stage == ProtocolStage.Start
        ? status is JobStatus.Scheduled or JobStatus.InProgress or JobStatus.Finished or JobStatus.Closed
        : status is JobStatus.InProgress or JobStatus.Finished or JobStatus.Closed;

    public static bool IsMissing(ProtocolStage stage, JobStatus status, JobProtocol protocol) =>
        protocol.ReceivedAtFor(stage) is null && (stage == ProtocolStage.Start ? StartDue : DeliveryDue).Contains(status);
}
