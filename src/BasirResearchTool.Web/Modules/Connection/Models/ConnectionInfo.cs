namespace BasirResearchTool.Web.Modules.Connection.Models;

/// <summary>
/// وضعیت یک اتصال به پل.
/// </summary>
public enum ConnectionKind
{
    /// <summary>سیستمی که پس از زدن «دکمه اتصال به سیستم» متصل شده و دستورات روی آن اجرا می‌شود.</summary>
    System,

    /// <summary>بیننده‌ی صرف (صفحه‌ی داشبورد که فقط وضعیت را می‌بیند).</summary>
    Viewer
}

public sealed class ConnectionInfo
{
    public string ConnectionId { get; init; } = "";
    public ConnectionKind Kind { get; init; }
    public string? Label { get; init; }
    public DateTimeOffset ConnectedAt { get; init; } = DateTimeOffset.UtcNow;

    public bool IsSystem => Kind == ConnectionKind.System;
}
