using BasirResearchTool.Core.RealTime;
using BasirResearchTool.Web.Modules.Goals.Models;
using BasirResearchTool.Web.Modules.Goals.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BasirResearchTool.Web.Pages;

/// <summary>
/// مدل صفحه‌ی «مشخص کردن هدف». OnGet فهرست می‌آورد، OnPost یک هدف می‌سازد و
/// آن را به همه‌ی کلاینت‌های پل پخش می‌کند (BroadcastGoalUpdateAsync).
/// </summary>
public sealed class GoalsModel : PageModel
{
    private readonly IGoalService _goals;
    private readonly IBridgeBroadcaster _broadcaster;

    public GoalsModel(IGoalService goals, IBridgeBroadcaster broadcaster)
    {
        _goals = goals;
        _broadcaster = broadcaster;
    }

    [BindProperty]
    public GoalInput Input { get; set; } = new();

    public IReadOnlyList<Goal> Goals { get; private set; } = Array.Empty<Goal>();
    public string? Message { get; private set; }

    public void OnGet()
    {
        Goals = _goals.All();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        Goals = _goals.All();

        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(Input.Title))
        {
            Message = "عنوان هدف الزامی است.";
            return Page();
        }

        var goal = _goals.Create(Input.Title, Input.Description);

        // broadcast به همه‌ی کلاینت‌ها (هم سمت وب، هم سمت چت اگر متصل باشد).
        await _broadcaster.BroadcastGoalUpdateAsync(new
        {
            kind = "created",
            goal
        }, ct);

        Message = $"هدف «{goal.Title}» با موفقیت ثبت شد.";
        Goals = _goals.All();
        return Page();
    }

    public sealed class GoalInput
    {
        public string Title { get; set; } = "";
        public string? Description { get; set; }
    }
}
