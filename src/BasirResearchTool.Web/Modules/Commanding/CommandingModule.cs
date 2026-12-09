using BasirResearchTool.Core.Modules;
using BasirResearchTool.Web.Modules.Commanding.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BasirResearchTool.Web.Modules.Commanding;

/// <summary>
/// ماژول دستورات: صف، اجراکننده، پردازشگر پس‌زمینه و تنظیمات را ثبت می‌کند.
/// </summary>
public sealed class CommandingModule : IModule
{
    public string Name => "Commanding";

    public void ConfigureServices(IServiceCollection services)
    {
        // Bind بخش Commanding به CommandingOptions. IOptions<CommandingOptions> به‌صورت خودکار
        // توسط فریمورک options ثبت می‌شود. configure delegate به‌صورت تنبل بعد از build شدن
        // container و در دسترس بودن IConfiguration اجرا می‌شود.
        services.AddOptions<CommandingOptions>()
            .Configure<IConfiguration>((opts, config) =>
            {
                config.GetSection("Commanding").Bind(opts);
            });

        // نمونه‌ی یکتای CommandQueue هم به‌عنوان concrete (برای POST /api/command)
        // و هم به‌عنوان ICommandQueue (برای BridgeHub و صفحات) ثبت می‌شود.
        services.AddSingleton<CommandQueue>();
        services.AddSingleton<ICommandQueue>(sp => sp.GetRequiredService<CommandQueue>());

        services.AddSingleton<CommandExecutor>();
        // AddHostedService از TryAddEnumerable استفاده می‌کند؛ ثبت مجدد در Program.cs بی‌اثر است.
        services.AddHostedService<CommandQueueProcessor>();
    }
}
