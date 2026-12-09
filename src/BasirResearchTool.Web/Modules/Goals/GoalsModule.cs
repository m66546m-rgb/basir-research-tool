using BasirResearchTool.Core.Modules;
using BasirResearchTool.Web.Modules.Goals.Services;

namespace BasirResearchTool.Web.Modules.Goals;

/// <summary>
/// ماژول اهداف: «مشخص کردن هدف» — ثبت و مدیریت هدف‌های پژوهشی.
/// </summary>
public sealed class GoalsModule : IModule
{
    public string Name => "Goals";

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IGoalService, GoalsService>();
    }
}
