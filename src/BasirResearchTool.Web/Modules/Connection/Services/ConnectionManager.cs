using System.Collections.Concurrent;
using BasirResearchTool.Web.Modules.Connection.Models;
// رفع ابهام نام: ConnectionInfo هم در ماژول ما هست هم در Microsoft.AspNetCore.Http
using ConnectionInfo = BasirResearchTool.Web.Modules.Connection.Models.ConnectionInfo;

namespace BasirResearchTool.Web.Modules.Connection.Services;

/// <summary>
/// قرارداد مدیریت اتصال‌ها به پل دوسویه.
/// دو نقش داریم: <see cref="ConnectionKind.System"/> (سیستمی که دستورات روی آن اجرا می‌شود)
/// و <see cref="ConnectionKind.Viewer"/> (بیننده‌ی صرف داشبورد).
/// </summary>
public interface IConnectionManager
{
    /// <summary>آیا حداقل یک سیستم متصل است؟</summary>
    bool IsSystemConnected { get; }

    /// <summary>وضعیت فعلی اتصال‌ها برای نمایش در داشبورد.</summary>
    ConnectionStatusDto CurrentStatus { get; }

    /// <summary>ثبت یک بیننده‌ی صرف (صفحه‌ی داشبورد).</summary>
    void AddViewer(string connectionId);

    /// <summary>ثبت اتصالِ سیستم (پس از زدن «دکمه اتصال به سیستم»).</summary>
    /// <returns>اطلاعات اتصال ثبت‌شده.</returns>
    ConnectionInfo RegisterSystem(string connectionId, string? label);

    /// <summary>حذف اتصال (هنگام قطع شدن).</summary>
    void Remove(string connectionId);

    /// <summary>فهرست همه‌ی اتصال‌های فعال.</summary>
    IReadOnlyList<ConnectionInfo> All();
}

/// <summary>
/// DTO نمایش وضعیت اتصال برای داشبورد و پخش SignalR.
/// </summary>
public readonly record struct ConnectionStatusDto(
    bool IsSystemConnected,
    int SystemCount,
    int ViewerCount,
    int TotalCount,
    DateTimeOffset? SystemConnectedAt,
    string? SystemLabel);

/// <summary>
/// پیاده‌سازی thread-safe با <see cref="ConcurrentDictionary{TKey,TValue}"/>.
/// Singleton در DI ثبت می‌شود.
/// </summary>
public sealed class ConnectionManager : IConnectionManager
{
    private readonly ConcurrentDictionary<string, ConnectionInfo> _connections = new();
    private readonly ILogger<ConnectionManager> _logger;

    public ConnectionManager(ILogger<ConnectionManager> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSystemConnected =>
        _connections.Values.Any(c => c.Kind == ConnectionKind.System);

    /// <inheritdoc />
    public ConnectionStatusDto CurrentStatus
    {
        get
        {
            var snapshot = _connections.Values.ToList();
            var systems = snapshot.Where(c => c.Kind == ConnectionKind.System).ToList();
            var viewers = snapshot.Count - systems.Count;
            var firstSystem = systems.MinBy(c => c.ConnectedAt);
            return new ConnectionStatusDto(
                IsSystemConnected,
                systems.Count,
                viewers,
                snapshot.Count,
                firstSystem?.ConnectedAt,
                firstSystem?.Label);
        }
    }

    /// <inheritdoc />
    public void AddViewer(string connectionId)
    {
        var info = new ConnectionInfo
        {
            ConnectionId = connectionId,
            Kind = ConnectionKind.Viewer,
            Label = null,
            ConnectedAt = DateTimeOffset.UtcNow
        };
        _connections[connectionId] = info;
        _logger.LogDebug("Viewer added: {ConnectionId}", connectionId);
    }

    /// <inheritdoc />
    public ConnectionInfo RegisterSystem(string connectionId, string? label)
    {
        var info = new ConnectionInfo
        {
            ConnectionId = connectionId,
            Kind = ConnectionKind.System,
            Label = label,
            ConnectedAt = DateTimeOffset.UtcNow
        };
        _connections[connectionId] = info;
        _logger.LogInformation("System registered: {ConnectionId} ({Label})", connectionId, label ?? "(no label)");
        return info;
    }

    /// <inheritdoc />
    public void Remove(string connectionId)
    {
        if (_connections.TryRemove(connectionId, out var removed))
        {
            _logger.LogDebug("Connection removed: {ConnectionId} ({Kind})", connectionId, removed.Kind);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ConnectionInfo> All()
    {
        // مرتب بر اساس زمان اتصال صعودی برای نمایش پایدار در داشبورد.
        return _connections.Values
            .OrderBy(c => c.ConnectedAt)
            .ToList();
    }
}
