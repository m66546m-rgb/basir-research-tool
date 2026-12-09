namespace BasirResearchTool.Web.Modules.Commanding.Dto;

/// <summary>
/// بدنه‌ی درخواست ثبت دستور (هم از POST /api/command هم از فرم وب).
/// </summary>
public sealed class SubmitCommandRequest
{
    /// <summary>متن دستور.</summary>
    public string Text { get; set; } = "";

    /// <summary>شناسه‌ی هدف پژوهشی مرتبط (اختیاری).</summary>
    public Guid? GoalId { get; set; }
}
