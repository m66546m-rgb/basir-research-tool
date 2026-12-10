using BasirResearchTool.Core.Modules;
using BasirResearchTool.Web.Modules.Commanding.Models;
using BasirResearchTool.Web.Modules.Commanding.Services;
using BasirResearchTool.Web.Modules.Connection.Services;
using BasirResearchTool.Web.Modules.Goals.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BasirResearchTool.Web.Pages;

/// <summary>
/// مدل صفحه‌ی داشبورد. وضعیت کلی پل را نمایش می‌دهد.
/// </summary>
public sealed class IndexModel : PageModel
{
    private readonly IConnectionManager _connections;
    private readonly ICommandQueue _queue;
    private readonly IGoalService _goals;

    public IndexModel(
        IConnectionManager connections,
        ICommandQueue queue,
        IGoalService goals,
        IEnumerable<IModule> modules)
    {
        _connections = connections;
        _queue = queue;
        _goals = goals;
        Modules = modules.OrderBy(m => m.Name).ToList();
    }

    public IReadOnlyList<IModule> Modules { get; }

    // آمار اتصال
    public bool IsSystemConnected => _connections.IsSystemConnected;
    public DateTimeOffset? SystemConnectedAt => _connections.CurrentStatus.SystemConnectedAt;
    public int ViewerCount => _connections.CurrentStatus.ViewerCount;

    // آمار دستورات
    public IReadOnlyList<CommandItem> RecentCommands { get; private set; } = Array.Empty<CommandItem>();
    public int TotalCommands { get; private set; }

    // آمار اهداف
    public int GoalCount => _goals.All().Count;

    public void OnGet()
    {
        var snapshot = _queue.Snapshot();
        TotalCommands = snapshot.Count;
        RecentCommands = snapshot.Take(8).ToList();
    }
}
