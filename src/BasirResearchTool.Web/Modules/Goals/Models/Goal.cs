namespace BasirResearchTool.Web.Modules.Goals.Models;

/// <summary>
/// یک هدف پژوهشی. کاربر از صفحه‌ی «مشخص کردن هدف» یا از هاب آن را ثبت می‌کند.
/// </summary>
public sealed class Goal
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Title { get; init; } = "";
    public string? Description { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public bool Completed { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
