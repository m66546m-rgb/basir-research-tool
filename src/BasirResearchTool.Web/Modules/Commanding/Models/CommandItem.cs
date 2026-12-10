using BasirResearchTool.Web.Modules.Commanding.Dto;

namespace BasirResearchTool.Web.Modules.Commanding.Models;

/// <summary>
/// نمایش قابل‌تغییر یک دستور در صف. وضعیت توسط <see cref="Services.CommandExecutor"/> به‌روز می‌شود.
/// دسترسی همزمان از چند ترد با <see cref="ConcurrentDictionary{TKey,TValue}"/> در
/// <see cref="Services.CommandQueue"/> ایمن می‌شود؛ تغییر فیلدها داخل آن کلاس هماهنگ است.
/// </summary>
public sealed class CommandItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Text { get; init; } = "";
    public CommandSource Source { get; init; }
    public Guid? GoalId { get; init; }

    public CommandStatus Status { get; set; } = CommandStatus.Queued;
    public string? Output { get; set; }
    public string? Error { get; set; }

    public DateTimeOffset QueuedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>
    /// ساخت DTO قابل‌سریال‌سازی برای API/SignalR.
    /// از یک snapshot immutable استفاده می‌کنیم تا وضعیت در زمان پخش تغییر نکند.
    /// </summary>
    public CommandDto ToDto() => new()
    {
        Id = Id,
        Text = Text,
        Source = Source.ToString(),
        GoalId = GoalId,
        Status = Status.ToString(),
        Output = Output,
        Error = Error,
        QueuedAt = QueuedAt,
        StartedAt = StartedAt,
        FinishedAt = FinishedAt
    };
}
