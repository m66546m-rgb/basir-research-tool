namespace BasirResearchTool.Web.Modules.Commanding.Models;

/// <summary>
/// چرخه‌ی زندگی یک دستور در صف.
/// </summary>
public enum CommandStatus
{
    /// <summary>در صف انتظار برای اجرا.</summary>
    Queued,

    /// <summary>در حال اجرا (شبیه‌سازی یا پوسته‌ی محلی).</summary>
    Running,

    /// <summary>با موفقیت اجرا شد.</summary>
    Succeeded,

    /// <summary>با خطا اجرا شد (خروجی غیر صفر یا استثنا).</summary>
    Failed,

    /// <summary>لغو شد (مثلاً قبل از اجرا یا با درخواست کاربر).</summary>
    Cancelled
}
