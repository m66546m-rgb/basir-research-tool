using BasirResearchTool.Web.Modules.Commanding.Models;
using BasirResearchTool.Web.Modules.Commanding.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BasirResearchTool.Web.Pages;

/// <summary>
/// مدل صفحه‌ی دستورات. OnGet تاریخچه نمایش می‌دهد، OnPost یک دستور با منبع Chat در صف می‌گذارد.
/// </summary>
public sealed class CommandsModel : PageModel
{
    private readonly ICommandQueue _queue;

    public CommandsModel(ICommandQueue queue)
    {
        _queue = queue;
    }

    [BindProperty]
    public CommandInput Input { get; set; } = new();

    public IReadOnlyList<CommandItem> Commands { get; private set; } = Array.Empty<CommandItem>();
    public string? Message { get; private set; }
    public Guid? LastId { get; private set; }

    public void OnGet()
    {
        Commands = _queue.Snapshot();
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid || string.IsNullOrWhiteSpace(Input.Text))
        {
            Message = "متن دستور الزامی است.";
            Commands = _queue.Snapshot();
            return Page();
        }

        var id = _queue.Enqueue(Input.Text, CommandSource.Chat, goalId: null);
        LastId = id;
        Message = $"دستور در صف قرار گرفت (شناسه: {id}).";
        Commands = _queue.Snapshot();
        return Page();
    }

    public sealed class CommandInput
    {
        public string Text { get; set; } = "";
    }
}
