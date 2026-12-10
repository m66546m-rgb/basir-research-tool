namespace BasirResearchTool.Web.Modules.Commanding.Dto;

/// <summary>
/// DTO یک دستور برای ارسال به کلاینت‌ها (SignalR / API).
/// Source و Status به‌صورت string سریال می‌شوند تا در سمت کلاینت بدون enum-parsing قابل خواندن باشند.
/// </summary>
public sealed class CommandDto
{
    public Guid Id { get; init; }
    public string Text { get; init; } = "";
    public string Source { get; init; } = "";
    public Guid? GoalId { get; init; }
    public string Status { get; init; } = "";
    public string? Output { get; init; }
    public string? Error { get; init; }
    public DateTimeOffset QueuedAt { get; init; }
    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? FinishedAt { get; init; }
}
