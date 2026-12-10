# Changelog — ابزار پژوهشی بصیر

همه‌ی تغییرات قابل‌توجه در این فایل ثبت می‌شود. نسخه‌ها از نسخه‌دهی معنایی (semver) پیروی می‌کنند
و تگ‌ها به‌صورت خودکار توسط نگهبان همگام (`scripts/sync-watch.sh`) زده می‌شوند.

## [Unreleased]

### Fixed (امنیت و کیفیت — این نسخه)
- **SECURITY** `CommandExecutor` (حالت LocalShell): پیش‌تر فقط «توکن اول» دستور با AllowList چک می‌شد؛
  یعنی «echo x; rm -rf ~» از فیلتر رد می‌شد. اکنون کل رشته‌ی دستور بررسی می‌شود:
  - نویسه‌های خطرناک پوسته ممنوع: `; & | \` $ ( ) < >` و خط جدید.
  - بلوک سخت برای توکن‌های مخرب (rm, mkfs, dd, shutdown, format, del, mv, cp, chmod, chown, kill, …).
  - مسیر «..» (traversal) ممنوع.
- `POST /api/command`: اعتبارسنجی ورودی (متن خالی → ۴۰۰ با پیام فارسی، سقف ۲۰۰۰ نویسه) به‌جای exception خام ۵۰۰.
- `Connect.cshtml`: اصلاح غلط املایی «وضعت» → «وضعیت».
- **کامپایل (کشف‌شده توسط CI):**
  - `IModule.cs` + Core: افزودن `Microsoft.Extensions.DependencyInjection.Abstractions` و using مربوط (CS0246).
  - `ConnectionManager.cs`: رفع ابهام نام `ConnectionInfo` با using alias (CS0104).
  - `Program.cs`: حذف فراخوانی نامعتبر `builder.Logging.LogInformation` (CS1929).
  - `_Layout.cshtml`: escape کردن `@microsoft` در کامنت HTML به `@@microsoft` (CS0103 — Razor داخل کامنت هم `@` را expression می‌گیرد).

### Added
- **CI**: `.github/workflows/ci.yml` — build و publish دات‌نت روی هر push/PR (تأیید کامپایل بدون نیاز به SDK محلی).
- `LICENSE` (MIT).
- `CHANGELOG.md` (همین فایل).

## [v0.1.5] — 2026-12-10
- به‌روزرسانی README (وضعیت نگهبان همگام).

## [v0.1.4] — 2026-12-10
- README: یادداشت نگهبان همگام با دروازه‌ی پایداری.

## [v0.1.3] — 2026-12-10
- `scripts/sync-watch.sh` v2: دروازه‌ی پایداری (مسدودسازی نشت توکن، حذف فایل حیاتی، شکستن آستانه‌های ساختار، هشدار بالانس آکولاد) + اصلاح شمارش مسیرهای تو در تو (Modules/Pages) و rollback هنگام شکست push.

## [v0.1.2] — 2026-12-10
- README: بخش نگهبان همگام.

## [v0.1.1] — 2026-12-10
- افزودن `scripts/sync-watch.sh` (نگهبان همگام نسخه‌ای: patch bump + commit + tag + push).

## [v0.1.0] — 2026-12-09
- انتشار اولیه: پل دوسویه‌ی اجرای دستورات — ASP.NET Core 8 + Razor Pages + SignalR + معماری ماژولار مستقل
  (ماژول‌های Connection / Commanding / Goals / RealTime)، داشبورد بلادرنگ، AllowList، مستندات `docs/`.
