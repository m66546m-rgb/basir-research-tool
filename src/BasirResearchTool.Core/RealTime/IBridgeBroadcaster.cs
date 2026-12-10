namespace BasirResearchTool.Core.RealTime;

/// <summary>
/// قرارداد پخش پیام به همه‌ی کلاینت‌های متصل به پل (SignalR).
/// این قرارداد در Core است تا ماژول‌های Commanding و Connection بتوانند بدون وابستگی به
/// پیاده‌سازی SignalR، وضعیت را به کلاینت‌ها پخش کنند (loose coupling).
/// </summary>
public interface IBridgeBroadcaster
{
    /// <summary>پخش به‌روزرسانی وضعیت یک دستور به همه‌ی طرف‌ها (چت + وب).</summary>
    Task BroadcastCommandUpdateAsync(object payload, CancellationToken ct = default);

    /// <summary>پخش تغییر وضعیت اتصال سیستم.</summary>
    Task BroadcastConnectionStateAsync(object payload, CancellationToken ct = default);

    /// <summary>پخش به‌روزرسانی یک هدف پژوهشی.</summary>
    Task BroadcastGoalUpdateAsync(object payload, CancellationToken ct = default);

    /// <summary>پخش یک رویداد خام/اعلان به همه.</summary>
    Task BroadcastNoticeAsync(string message, CancellationToken ct = default);
}
