namespace Pinta.Modules.Support.Domain;

/// <summary>Serialized as <c>open</c> and <c>closed</c>.</summary>
public enum TicketStatus
{
    Open,
    Closed,
}

/// <summary>Who reported it, as the role they had when they did (T1.1).</summary>
public enum TicketRole
{
    Client,
    Painter,
}

/// <summary>
/// A problem a client or painter reports from the app (T1.1). The first <see cref="TicketMessage"/> is their
/// description; the admins answer, close and reopen it (A6.1).
/// </summary>
public sealed class SupportTicket
{
    public const int MaxText = 2000;
    public const int MinDescription = 10;
    public const int MaxContext = 500;

    /// <summary>Reports per user and Lisbon day (decision of 2026-11-30).</summary>
    public const int DailyLimit = 5;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid UserId { get; init; }

    public TicketRole Role { get; init; }

    public TicketStatus Status { get; private set; } = TicketStatus.Open;

    public string? Page { get; init; }

    public string? UserAgent { get; init; }

    public Guid? ScreenshotFileId { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public List<TicketMessage> Messages { get; init; } = [];

    public TicketMessage Add(Guid authorId, bool fromStaff, string text, DateTimeOffset at)
    {
        var message = new TicketMessage { TicketId = Id, AuthorId = authorId, FromStaff = fromStaff, Text = text.Trim(), CreatedAt = at };
        Messages.Add(message);
        UpdatedAt = at;
        return message;
    }

    public void Close(DateTimeOffset at)
    {
        Status = TicketStatus.Closed;
        ClosedAt = at;
        UpdatedAt = at;
    }

    public void Reopen(DateTimeOffset at)
    {
        Status = TicketStatus.Open;
        ClosedAt = null;
        UpdatedAt = at;
    }
}

public sealed class TicketMessage
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid TicketId { get; init; }

    public Guid AuthorId { get; init; }

    /// <summary>Written by an admin (shown as Pinta to the user).</summary>
    public bool FromStaff { get; init; }

    public required string Text { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
