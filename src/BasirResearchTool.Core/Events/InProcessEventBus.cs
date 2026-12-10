using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace BasirResearchTool.Core.Events;

/// <summary>
/// قرارداد یک رویداد درون‌پروسه‌ای که ماژول‌ها آن را منتشر/دریافت می‌کنند.
/// ماژول‌ها بدون وابستگی مستقیم به هم، از طریق این گذرگاه با هم صحبت می‌کنند.
/// </summary>
public interface IDomainEvent
{
    DateTimeOffset OccurredAt { get; }
}

/// <summary>
/// هندلر رویداد. هر ماژول برای رویدادهای موردنظر خود یک هندلر ثبت می‌کند.
/// </summary>
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent @event, CancellationToken ct = default);
}

/// <summary>
/// گذرگاه رویداد درون‌پروسه‌ای سبک، مبتنی بر دیکشنری همزمان از هندلرها.
/// برای پروژه‌های بزرگ‌تر می‌توان آن را با MediatR یا یک Channel-backed bus جایگزین کرد.
/// </summary>
public interface IEventBus
{
    /// <summary>ثبت یک هندلر برای نوع رویداد مشخص.</summary>
    void Subscribe<TEvent>(IDomainEventHandler<TEvent> handler) where TEvent : IDomainEvent;

    /// <summary>انتشار رویداد به همه‌ی هندلرهای ثبت‌شده (به‌صورت موازی، best-effort).</summary>
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : IDomainEvent;
}

public sealed class InProcessEventBus : IEventBus
{
    private readonly ConcurrentDictionary<Type, List<object>> _handlers = new();
    private readonly ILogger<InProcessEventBus>? _logger;

    public InProcessEventBus(ILogger<InProcessEventBus>? logger = null) => _logger = logger;

    public void Subscribe<TEvent>(IDomainEventHandler<TEvent> handler) where TEvent : IDomainEvent
    {
        var key = typeof(TEvent);
        var list = _handlers.GetOrAdd(key, _ => new List<object>());
        lock (list)
        {
            list.Add(handler);
        }
        _logger?.LogDebug("Subscribed handler {Handler} for {Event}", handler.GetType().Name, key.Name);
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default) where TEvent : IDomainEvent
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var list))
            return;

        List<object> snapshot;
        lock (list)
        {
            snapshot = list.ToList();
        }

        foreach (var h in snapshot)
        {
            try
            {
                if (h is IDomainEventHandler<TEvent> typed)
                    await typed.HandleAsync(@event, ct);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Handler {Handler} failed for {Event}", h.GetType().Name, typeof(TEvent).Name);
            }
        }
    }
}
