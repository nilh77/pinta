using System.Security.Cryptography;

namespace Pinta.Modules.Jobs.Domain;

/// <summary>
/// The client's rating of the painter (C5.9): created as an invitation when the job closes, answered once through its
/// one-time <see cref="Token"/>. A hidden comment keeps its rating in the painter's average (A4.4).
/// </summary>
public sealed class Review
{
    public const int MaxComment = 500;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid JobId { get; init; }

    public Guid PainterId { get; init; }

    public Guid ClientId { get; init; }

    /// <summary>32 random bytes in base64url: the link is the only key, so it must not be guessable.</summary>
    public string Token { get; init; } = Base64UrlToken();

    public DateTimeOffset CreatedAt { get; init; }

    public int? Rating { get; private set; }

    public string? Comment { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    public DateTimeOffset? CommentHiddenAt { get; private set; }

    public Guid? CommentHiddenBy { get; private set; }

    public bool IsSubmitted => SubmittedAt is not null;

    public void Submit(int rating, string? comment, DateTimeOffset at)
    {
        Rating = rating;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        SubmittedAt = at;
    }

    public void HideComment(Guid adminId, DateTimeOffset at)
    {
        CommentHiddenAt = at;
        CommentHiddenBy = adminId;
    }

    public void ShowComment()
    {
        CommentHiddenAt = null;
        CommentHiddenBy = null;
    }

    private static string Base64UrlToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
