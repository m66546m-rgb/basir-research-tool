using BasirResearchTool.Web.Modules.Goals.Models;

namespace BasirResearchTool.Web.Modules.Goals.Services;

/// <summary>
/// قرارداد سرویس مدیریت هدف‌های پژوهشی.
/// </summary>
public interface IGoalService
{
    /// <summary>ثبت یک هدف جدید.</summary>
    Goal Create(string title, string? description);

    /// <summary>فهرست همه‌ی هدف‌ها (جدیدترین اول).</summary>
    IReadOnlyList<Goal> All();

    /// <summary>گرفتن یک هدف با شناسه.</summary>
    Goal? Get(Guid id);

    /// <summary>علامت‌گذاری هدف به‌عنوان تکمیل‌شده.</summary>
    bool MarkCompleted(Guid id);

    /// <summary>حذف یک هدف.</summary>
    bool Delete(Guid id);
}
