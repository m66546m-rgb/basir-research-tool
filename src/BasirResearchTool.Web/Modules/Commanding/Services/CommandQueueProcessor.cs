using BasirResearchTool.Core.RealTime;
using BasirResearchTool.Web.Modules.Commanding.Models;
using Microsoft.Extensions.Hosting;

namespace BasirResearchTool.Web.Modules.Commanding.Services;

/// <summary>
/// سرویس پس‌زمینه‌ی پردازش صف دستورات.
/// به‌صورت پیوسته از <see cref="ICommandQueue.Reader"/> می‌خواند، هر آیتم را با
/// <see cref="CommandExecutor"/> اجرا می‌کند و پس از هر تغییر وضعیت، نتیجه را به
/// همه‌ی کلاینت‌های پل پخش می‌کند (<see cref="IBridgeBroadcaster"/>).
/// یک خطای تک‌آیتمی کل پردازشگر را نمی‌کشد.
/// </summary>
public sealed class CommandQueueProcessor : BackgroundService
{
    private readonly ICommandQueue _queue;
    private readonly CommandExecutor _executor;
    private readonly IBridgeBroadcaster _broadcaster;
    private readonly ILogger<CommandQueueProcessor> _logger;

    public CommandQueueProcessor(
        ICommandQueue queue,
        CommandExecutor executor,
        IBridgeBroadcaster broadcaster,
        ILogger<CommandQueueProcessor> logger)
    {
        _queue = queue;
        _executor = executor;
        _broadcaster = broadcaster;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("CommandQueueProcessor started.");

        try
        {
            await foreach (var item in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    // علامت‌گذاری به‌عنوان در حال اجرا و broadcast آن (تا کلاینت‌ها بلافاصله ببینند).
                    item.Status = CommandStatus.Running;
                    item.StartedAt = DateTimeOffset.UtcNow;
                    await BroadcastAsync(item, stoppingToken);

                    // اجرای واقعی (شبیه‌سازی یا پوسته). executor وضعیت نهایی را ست می‌کند.
                    await _executor.ExecuteAsync(item, stoppingToken);

                    // broadcast نتیجه‌ی نهایی (Succeeded/Failed/Cancelled).
                    await BroadcastAsync(item, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    throw; // خروج تمیز هنگام shutdown.
                }
                catch (Exception ex)
                {
                    // یک خطای تک‌آیتمی نباید پردازشگر را بکشد؛ فقط لاگ و broadcast خطا.
                    _logger.LogError(ex, "Error processing command {Id}.", item.Id);
                    try
                    {
                        item.Status = CommandStatus.Failed;
                        item.Error ??= ex.Message;
                        item.FinishedAt ??= DateTimeOffset.UtcNow;
                        await BroadcastAsync(item, stoppingToken);
                    }
                    catch
                    {
                        // خطای ثانویه در broadcast را نادیده می‌گیریم تا حلقه ادامه یابد.
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // expected on shutdown.
        }
        finally
        {
            _logger.LogInformation("CommandQueueProcessor stopped.");
        }
    }

    private Task BroadcastAsync(CommandItem item, CancellationToken ct)
        => _broadcaster.BroadcastCommandUpdateAsync(item.ToDto(), ct);
}
