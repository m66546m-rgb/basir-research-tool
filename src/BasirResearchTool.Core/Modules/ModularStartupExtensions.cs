using System.Reflection;
using BasirResearchTool.Core.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace BasirResearchTool.Core.Modules;

/// <summary>
/// متدهای کمکی برای کشف و بارگذاری خودکار ماژول‌ها در زمان راه‌اندازی.
/// ماژول‌ها را در اسمبلی مشخص جستجو می‌کند و <see cref="IModule.ConfigureServices"/> را روی هر کدام فراخوانی می‌کند.
/// </summary>
public static class ModularStartupExtensions
{
    /// <summary>
    /// کشف و بارگذاری همه‌ی ماژول‌های پیاده‌ساز <see cref="IModule"/> در اسمبلی مشخص.
    /// </summary>
    /// <param name="services">کالکشن سرویس‌ها.</param>
    /// <param name="assembly">اسمبلی برای جستجو (پیش‌فرض: اسمبلی فراخوان‌کننده).</param>
    /// <returns>فهرست ماژول‌های بارگذاری‌شده (برای لاگ/دیاگنوستیک).</returns>
    public static IReadOnlyList<IModule> AddModules(this IServiceCollection services, Assembly? assembly = null)
    {
        assembly ??= Assembly.GetCallingAssembly();

        var moduleTypes = assembly.GetTypes()
            .Where(t => typeof(IModule).IsAssignableFrom(t)
                        && t is { IsClass: true, IsAbstract: false }
                        && t.GetConstructor(Type.EmptyTypes) is not null)
            .ToList();

        var loaded = new List<IModule>(moduleTypes.Count);
        foreach (var type in moduleTypes)
        {
            var module = (IModule)Activator.CreateInstance(type)!;
            module.ConfigureServices(services);
            services.AddSingleton(module); // برای نمایش در داشبورد «ماژول‌های بارگذاری‌شده»
            loaded.Add(module);
        }

        services.AddSingleton(loaded);
        return loaded;
    }
}
