# کلاینت SignalR (جاوااسکریپت)

این پروژه از کتابخانه‌ی **`@microsoft/signalr`** (نسخه ۸.x) استفاده می‌کند.

برای سادگی، در `_Layout.cshtml` نسخه‌ی مینیفاید از CDN بارگذاری می‌شود:

```html
<script src="https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/8.0.7/signalr.min.js"
        crossorigin="anonymous"></script>
```

## حالت آفلاین / بارگذاری محلی

اگر محیط شما به CDN دسترسی ندارد، فایل را به‌صورت محلی ارائه دهید:

```bash
npm view @microsoft/signalr version
npm install @microsoft/signalr
# سپس کپی کنید:
cp node_modules/@microsoft/signalr/dist/browser/signalr.js \
   src/BasirResearchTool.Web/wwwroot/js/signalr/dist/browser/signalr.js
cp node_modules/@microsoft/signalr/dist/browser/signalr.min.js \
   src/BasirResearchTool.Web/wwwroot/js/signalr/dist/browser/signalr.min.js
```

سپس در `_Layout.cshtml` آدرس CDN را با مسیر محلی جایگزین کنید:

```html
<script src="/js/signalr/dist/browser/signalr.min.js"></script>
```

> توجه: به‌دلیل مجوزهای این محیط، فایل باینری/مینیفاید کتابخانه در مخزن قرار داده نشده است.
> فقط همین راهنما برای پین کردن نسخه و راه‌اندازی محلی موجود است.
