using BasirResearchTool.Core.Modules;
using BasirResearchTool.Core.RealTime;

namespace BasirResearchTool.Web.Modules.RealTime;

/// <summary>
/// ماژول بلادرنگ: هاب پل و پخش‌کننده را ثبت می‌کند.
/// ترتیب بارگذاری این ماژول باید پیش از Connection/Commanding باشد تا
/// IBridgeBroadcaster پیش از استفاده‌ی آن‌ها در دسترس باشد.
/// </summary>
public sealed class RealTimeModule : IModule
{
    public string Name => "RealTime";

    public void ConfigureServices(IServiceCollection services)
    {
        // هاب با MapHub مستقیماً در Program.cs مپ می‌شود؛ اینجا فقط broadcaster را ثبت می‌کنیم.
        services.AddSingleton<IBridgeBroadcaster, BridgeBroadcaster>();
    }
}
