namespace BasirResearchTool.Web.Modules.Commanding;

/// <summary>
/// تنظیمات ماژول دستورات. از بخش <c>Commanding</c> در appsettings بایند می‌شود.
/// </summary>
public sealed record CommandingOptions
{
    /// <summary>Simulation | LocalShell.</summary>
    public string ExecutionMode { get; init; } = "Simulation";

    /// <summary>تأخیر شبیه‌سازی به میلی‌ثانیه.</summary>
    public int SimulationDelayMs { get; init; } = 800;

    /// <summary>فهرست دستورات مجاز در حالت LocalShell (توکن اول، case-insensitive).</summary>
    public string[] AllowList { get; init; } = Array.Empty<string>();

    /// <summary>حداکثر تعداد آیتم نگه‌داشته‌شده در تاریخچه.</summary>
    public int MaxHistory { get; init; } = 200;
}
