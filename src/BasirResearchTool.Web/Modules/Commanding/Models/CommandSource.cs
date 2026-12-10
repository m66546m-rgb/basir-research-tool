namespace BasirResearchTool.Web.Modules.Commanding.Models;

/// <summary>
/// منبع ثبت یک دستور در صف.
/// </summary>
public enum CommandSource
{
    /// <summary>دستور از سمت چت/دستیار (POST /api/command) آمده.</summary>
    Chat,

    /// <summary>دستور از صفحه‌ی وب/اهداف (SubmitCommand روی هاب) آمده.</summary>
    GoalsPage
}
