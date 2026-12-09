using BasirResearchTool.Core.RealTime;
using Microsoft.AspNetCore.SignalR;

namespace BasirResearchTool.Web.Modules.RealTime;

/// <summary>
/// هاب مرکزی پل دوسویه. همه‌ی اتصال‌ها و دستورات از اینجا رد می‌شوند.
/// کلاینت‌ها (سمت وب / صفحه‌ی هدف) از طریق این هاب دستور می‌فرستند و
/// سمت «چت» از طریق POST /api/command. نتیجه به همه پخش می‌شود.
/// </summary>
public sealed class BridgeHub : Hub
{
    private readonly Commanding.Services.ICommandQueue _queue;
    private readonly Connection.Services.IConnectionManager _connections;
    private readonly Goals.Services.IGoalService _goals;
    private readonly ILogger<BridgeHub> _logger;

    public BridgeHub(
        Commanding.Services.ICommandQueue queue,
        Connection.Services.IConnectionManager connections,
        Goals.Services.IGoalService goals,
        ILogger<BridgeHub> logger)
    {
        _queue = queue;
        _connections = connections;
        _goals = goals;
        _logger = logger;
    }

    /// <summary>کلاینت سیستم را «متصل» اعلام می‌کند (دکمه‌ی اتصال به سیستم).</summary>
    public async Task ConnectSystem(string? label)
    {
        var info = _connections.RegisterSystem(Context.ConnectionId, label);
        _logger.LogInformation("System connected: {ConnectionId} ({Label})", info.ConnectionId, info.Label);
        await Clients.All.SendAsync("SystemConnected", info);
    }

    /// <summary>کلاینت (سمت وب / صفحه‌ی هدف) یک دستور ثبت می‌کند.</summary>
    public async Task<Guid> SubmitCommand(string text, Guid? goalId)
    {
        var id = _queue.Enqueue(text, Commanding.Models.CommandSource.GoalsPage, goalId);
        _logger.LogInformation("Command enqueued from web: {Id} ({Text})", id, text);
        return id;
    }

    /// <summary>کلاینت یک هدف پژوهشی جدید اعلام می‌کند («مشخص کردن هدف»).</summary>
    public async Task<Guid> DeclareGoal(string title, string? description)
    {
        var goal = _goals.Create(title, description);
        _logger.LogInformation("Goal declared: {Id} ({Title})", goal.Id, goal.Title);
        await Clients.All.SendAsync("GoalDeclared", goal);
        return goal.Id;
    }

    /// <summary>کلاینت وضعیت فعلی همه‌ی دستورات را درخواست می‌کند (برای همگام‌سازی اولیه).</summary>
    public async Task SyncAll()
    {
        await Clients.Caller.SendAsync("SyncCommands", _queue.Snapshot());
        await Clients.Caller.SendAsync("SyncGoals", _goals.All());
    }

    public override async Task OnConnectedAsync()
    {
        _connections.AddViewer(Context.ConnectionId);
        _logger.LogDebug("Viewer connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _connections.Remove(Context.ConnectionId);
        _logger.LogDebug("Connection removed: {ConnectionId}", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}

/// <summary>
/// پیاده‌سازی <see cref="IBridgeBroadcaster"/> با IHubContext. پیام‌ها را به همه‌ی کلاینت‌های
/// متصل به <see cref="BridgeHub"/> پخش می‌کند.
/// </summary>
public sealed class BridgeBroadcaster : IBridgeBroadcaster
{
    private readonly IHubContext<BridgeHub> _hub;
    private readonly ILogger<BridgeBroadcaster> _logger;

    public BridgeBroadcaster(IHubContext<BridgeHub> hub, ILogger<BridgeBroadcaster> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task BroadcastCommandUpdateAsync(object payload, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("CommandUpdated", payload, ct);

    public Task BroadcastConnectionStateAsync(object payload, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("ConnectionStateChanged", payload, ct);

    public Task BroadcastGoalUpdateAsync(object payload, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("GoalUpdated", payload, ct);

    public Task BroadcastNoticeAsync(string message, CancellationToken ct = default)
        => _hub.Clients.All.SendAsync("Notice", message, ct);
}
