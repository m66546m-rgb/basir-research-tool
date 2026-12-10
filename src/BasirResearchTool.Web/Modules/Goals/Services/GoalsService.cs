using System.Collections.Concurrent;
using BasirResearchTool.Web.Modules.Goals.Models;

namespace BasirResearchTool.Web.Modules.Goals.Services;

/// <summary>
/// پیاده‌سازی thread-safe با <see cref="ConcurrentDictionary{TKey,TValue}"/>.
/// Singleton در DI ثبت می‌شود.
/// </summary>
public sealed class GoalsService : IGoalService
{
    private readonly ConcurrentDictionary<Guid, Goal> _goals = new();
    private readonly ILogger<GoalsService> _logger;

    public GoalsService(ILogger<GoalsService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Goal Create(string title, string? description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("عنوان هدف خالی است.", nameof(title));

        var goal = new Goal
        {
            Title = title.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
        };
        _goals[goal.Id] = goal;
        _logger.LogInformation("Goal created: {Id} ({Title})", goal.Id, goal.Title);
        return goal;
    }

    /// <inheritdoc />
    public IReadOnlyList<Goal> All()
    {
        // جدیدترین اول برای نمایش طبیعی‌تر.
        return _goals.Values
            .OrderByDescending(g => g.CreatedAt)
            .ToList();
    }

    /// <inheritdoc />
    public Goal? Get(Guid id) => _goals.TryGetValue(id, out var goal) ? goal : null;

    /// <inheritdoc />
    public bool MarkCompleted(Guid id)
    {
        if (!_goals.TryGetValue(id, out var goal))
            return false;

        goal.Completed = true;
        goal.CompletedAt = DateTimeOffset.UtcNow;
        _logger.LogInformation("Goal marked completed: {Id}", id);
        return true;
    }

    /// <inheritdoc />
    public bool Delete(Guid id)
    {
        var removed = _goals.TryRemove(id, out _);
        if (removed)
            _logger.LogInformation("Goal deleted: {Id}", id);
        return removed;
    }
}
