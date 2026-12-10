using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BasirResearchTool.Web.Pages;

/// <summary>
/// مدل صفحه‌ی اتصال. خود اتصال سمت کلاینت با SignalR انجام می‌شود؛ این فقط رندر است.
/// </summary>
public sealed class ConnectModel : PageModel
{
    public void OnGet()
    {
        // بدون منطق سمت سرور؛ تمام تعامل از طریق /bridge و site.js.
    }
}
