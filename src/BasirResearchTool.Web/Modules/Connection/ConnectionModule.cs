using BasirResearchTool.Core.Modules;
using BasirResearchTool.Web.Modules.Connection.Services;

namespace BasirResearchTool.Web.Modules.Connection;

/// <summary>
/// ماژول اتصال: مدیریت کلاینت‌های متصل به پل (سیستم + بیننده).
/// <see cref="IConnectionManager"/> را به‌صورت Singleton ثبت می‌کند.
/// </summary>
public sealed class ConnectionModule : IModule
{
    public string Name => "Connection";

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IConnectionManager, ConnectionManager>();
    }
}
