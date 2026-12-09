# ماژول‌ها — ابزار پژوهشی بصیر

| ماژول | نقش | نوع‌های کلیدی | توضیح |
|-------|-----|---------------|-------|
| **RealTime** | بلادرنگ و پخش | `BridgeHub` · `BridgeBroadcaster` · `RealTimeModule` | هاب مرکزی پل دوسویه را نگه می‌دارد و پیاده‌سازی `IBridgeBroadcaster` را با `IHubContext` ثبت می‌کند. باید پیش از سایر ماژول‌ها بارگذاری شود تا broadcaster در DI موجود باشد. |
| **Connection** | مدیریت اتصال | `IConnectionManager` · `ConnectionManager` · `ConnectionInfo` · `ConnectionStatusDto` | دو نقش اتصال را ردیابی می‌کند: `System` (ماشینی که دستورات روی آن اجرا می‌شود) و `Viewer` (بیننده‌ی داشبورد). با `ConcurrentDictionary` thread-safe است. |
| **Commanding** | صف و اجرای دستور | `ICommandQueue` · `CommandQueue` · `CommandExecutor` · `CommandQueueProcessor` · `CommandItem` · `CommandDto` · `CommandSource` · `CommandStatus` · `CommandingOptions` | دستورات از هر دو منبع (چت/API و وب/Hub) در یک صف مرکزی قرار می‌گیرند، توسط `CommandQueueProcessor` (HostedService) به ترتیب اجرا می‌شوند و نتیجه به همه پخش می‌شود. دو حالت اجرا: `Simulation` و `LocalShell` (با allow-list). |
| **Goals** | مدیریت اهداف | `IGoalService` · `GoalsService` · `Goal` · `GoalsModule` | «مشخص کردن هدف» — ثبت/لیست/تکمیل/حذف هدف‌های پژوهشی. با `ConcurrentDictionary` thread-safe است. |

## ترتیب بارگذاری

کشف ماژول‌ها با رفلکشن انجام می‌شود؛ ترتیب دقیق تضمین‌نشده است اما به‌خاطر
استفاده از Singleton/Hosted با resolution تنبل، ترتیب ثبت سرویس‌ها اهمیت ندارد.
تنها قید: `IBridgeBroadcaster` باید پیش از شروع `CommandQueueProcessor` در DI موجود
باشد — و چون hosted serviceها در زمان `app.Run()` (پس از ساخت کامل container) resolve
می‌شوند، این شرط همیشه برقرار است.

## الحاق ماژول جدید

۱. یک پوشه‌ی جدید در `Modules/MyFeature/` بسازید.
۲. کلاس `MyFeatureModule : IModule` با `Name => "MyFeature"` و `ConfigureServices` بسازید.
۳. مدل/سرویس/DTOهای خود را در همان پوشه قرار دهید.
۴. ماژول به‌صورت خودکار در راه‌اندازی کشف و بارگذاری می‌شود — نیازی به تغییر `Program.cs` نیست.
