using BasirResearchTool.Web.Modules.Commanding.Models;
using System.Threading.Channels;

namespace BasirResearchTool.Web.Modules.Commanding.Services;

/// <summary>
/// قرارداد صف دستورات مرکزی. هم از سمت چت (POST /api/command) و هم از سمت وب
/// (SubmitCommand روی هاب) به این صف داده اضافه می‌شود و <see cref="CommandQueueProcessor"/>
/// آن‌ها را به ترتیب اجرا می‌کند.
/// </summary>
public interface ICommandQueue
{
    /// <summary>ثبت یک دستور جدید در صف. شناسه‌ی دستور را برمی‌گرداند.</summary>
    Guid Enqueue(string text, CommandSource source, Guid? goalId);

    /// <summary>snapshot از همه‌ی دستورات (جدیدترین اول) برای نمایش در داشبورد/همگام‌سازی.</summary>
    IReadOnlyList<CommandItem> Snapshot();

    /// <summary>گرفتن یک دستور با شناسه.</summary>
    CommandItem? Get(Guid id);

    /// <summary>کانال خواندن برای مصرف توسط پردازنده‌ی پس‌زمینه.</summary>
    ChannelReader<CommandItem> Reader { get; }
}
