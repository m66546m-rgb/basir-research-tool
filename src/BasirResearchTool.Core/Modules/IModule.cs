using Microsoft.Extensions.DependencyInjection;

namespace BasirResearchTool.Core.Modules;

/// <summary>
/// قرارداد یک ماژول مستقل در معماری ماژولار.
/// هر ماژول اینترفیس را پیاده می‌کند و سرویس‌های خود را در <see cref="ConfigureServices"/>
/// ثبت می‌کند. میزبان وب در زمان راه‌اندازی همه‌ی ماژول‌ها را کشف و بارگذاری می‌کند.
/// </summary>
public interface IModule
{
    /// <summary>
    /// نام ماژول (یکتا). برای لاگ و ردیابی.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// ثبت سرویس‌های ماژول در <see cref="IServiceCollection"/>.
    /// </summary>
    void ConfigureServices(IServiceCollection services);
}
