using System.Collections.Concurrent;
using System.Threading.Channels;
using BasirResearchTool.Web.Modules.Commanding.Models;
using Microsoft.Extensions.Options;

namespace BasirResearchTool.Web.Modules.Commanding.Services;

/// <summary>
/// پیاده‌سازی thread-safe صف دستورات.
/// - نگه‌داری تاریخچه با <see cref="ConcurrentDictionary{TKey,TValue}"/> (lookup سریع با Id).
/// - لوله‌ی پردازش با <see cref="Channel"/> (FIFO، تک‌مصرف‌کننده).
/// - trimming تاریخچه بر اساس <see cref="CommandingOptions.MaxHistory"/>.
/// </summary>
public sealed class CommandQueue : ICommandQueue
{
    private readonly ConcurrentDictionary<Guid, CommandItem> _items = new();
    private readonly Channel<CommandItem> _channel;
    private readonly CommandingOptions _options;
    private readonly ILogger<CommandQueue> _logger;

    public CommandQueue(IOptions<CommandingOptions> options, ILogger<CommandQueue> logger)
    {
        _options = options.Value;
        _logger = logger;
        // کانال نامحدود — هرگز جلوی تولیدکننده را نگیریم؛ پردازشگر با سرعت خودش می‌خواند.
        _channel = Channel.CreateUnbounded<CommandItem>(new UnboundedChannelOptions
        {
            SingleReader = true,   // فقط CommandQueueProcessor می‌خواند
            SingleWriter = false   // چند تولیدکننده: هاب + API + صفحات وب
        });
    }

    /// <inheritdoc />
    public ChannelReader<CommandItem> Reader => _channel.Reader;

    /// <inheritdoc />
    public Guid Enqueue(string text, CommandSource source, Guid? goalId)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("متن دستور خالی است.", nameof(text));

        var item = new CommandItem
        {
            Text = text.Trim(),
            Source = source,
            GoalId = goalId
        };

        _items[item.Id] = item;
        _channel.Writer.TryWrite(item);

        TrimHistoryIfNeeded();
        _logger.LogInformation("Command enqueued: {Id} ({Source}) → {Text}", item.Id, source, item.Text);
        return item.Id;
    }

    /// <inheritdoc />
    public IReadOnlyList<CommandItem> Snapshot()
    {
        // جدیدترین اول برای نمایش طبیعی‌تر در داشبورد تاریخچه.
        return _items.Values
            .OrderByDescending(c => c.QueuedAt)
            .ToList();
    }

    /// <inheritdoc />
    public CommandItem? Get(Guid id) => _items.TryGetValue(id, out var item) ? item : null;

    /// <summary>
    /// trimming تاریخچه به <see cref="CommandingOptions.MaxHistory"/> (قدیمی‌ترین حذف می‌شود).
    /// </summary>
    private void TrimHistoryIfNeeded()
    {
        var max = _options.MaxHistory > 0 ? _options.MaxHistory : 200;
        if (_items.Count <= max)
            return;

        var toRemove = _items.Values
            .OrderBy(c => c.QueuedAt)
            .Take(_items.Count - max)
            .Select(c => c.Id)
            .ToList();

        foreach (var id in toRemove)
        {
            _items.TryRemove(id, out _);
        }

        if (toRemove.Count > 0)
            _logger.LogDebug("Trimmed {Count} old command(s) from history", toRemove.Count);
    }
}
