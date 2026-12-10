using BasirResearchTool.Core.Events;
using BasirResearchTool.Core.Modules;
using BasirResearchTool.Web.Modules.Commanding.Dto;
using BasirResearchTool.Web.Modules.Commanding.Services;
using BasirResearchTool.Web.Modules.RealTime;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// --- سرویس‌های پایه ---
builder.Services.AddRazorPages();
builder.Services.AddSignalR(opts =>
{
    opts.EnableDetailedErrors = builder.Environment.IsDevelopment();
    opts.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    opts.KeepAliveInterval = TimeSpan.FromSeconds(15);
});

// --- گذرگاه رویداد درون‌پروسه‌ای ---
builder.Services.AddSingleton<IEventBus, InProcessEventBus>();

// --- کشف و بارگذاری خودکار ماژول‌ها (معماری ماژولار مستقل) ---
// ترتیب: ابتدا RealTime، سپس Connection، Commanding، Goals
var loadedModules = builder.Services.AddModules(typeof(Program).Assembly);
foreach (var m in loadedModules)
{
    builder.Logging.LogInformation("[Module] Loaded: {Name}", m.Name);
}

var app = builder.Build();

// --- pipeline ---
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapRazorPages();
// هاب پل دوسویه — تمام اتصال‌ها و دستورات از اینجا رد می‌شوند.
app.MapHub<BridgeHub>("/bridge");

// --- endpoint API سبک برای ارسال دستور از سمت «چت» (مثلاً وب‌هوک از دستیار) ---
app.MapPost("/api/command", async (CommandQueue queue,
                                   SubmitCommandRequest req,
                                   System.Threading.CancellationToken ct) =>
{
    // اعتبارسنجی ورودی: متن خالی/نامعتبر → 400 (نه 500 با exception خام)
    if (req is null || string.IsNullOrWhiteSpace(req.Text))
        return Results.BadRequest(new { error = "متن دستور (text) الزامی است." });
    if (req.Text.Length > 2000)
        return Results.BadRequest(new { error = "متن دستور بیش از حد طولانی است (حداکثر ۲۰۰۰ نویسه)." });

    var id = queue.Enqueue(req.Text.Trim(), BasirResearchTool.Web.Modules.Commanding.Models.CommandSource.Chat, req.GoalId);
    return Results.Ok(new { id });
});

app.Run();
