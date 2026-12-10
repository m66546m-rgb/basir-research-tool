using System.Diagnostics;
using System.Text;
using BasirResearchTool.Web.Modules.Commanding.Models;
using Microsoft.Extensions.Options;

namespace BasirResearchTool.Web.Modules.Commanding.Services;

/// <summary>
/// اجراکننده‌ی دستورات. دو حالت دارد:
/// <list type="bullet">
///   <item><description><c>Simulation</c>: شبیه‌سازی — تأخیر + خروجی ساختگی.</description></item>
///   <item><description><c>LocalShell</c>: اجرای واقعی روی ماشین میزبان، **فقط** برای دستوراتی که
///   توکن اولشان در <see cref="CommandingOptions.AllowList"/> باشد (case-insensitive).</description></item>
/// </list>
/// امنیت: در حالت LocalShell هیچ‌گاه دستوری خارج از AllowList اجرا نمی‌شود.
/// </summary>
public sealed class CommandExecutor
{
    private readonly CommandingOptions _options;
    private readonly ILogger<CommandExecutor> _logger;
    private readonly bool _isWindows = OperatingSystem.IsWindows();

    public CommandExecutor(IOptions<CommandingOptions> options, ILogger<CommandExecutor> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// اجرای یک دستور و به‌روزرسانی وضعیت آن.
    /// آیتم ورودی را درجا (mutate) به‌روز می‌کند و همان را برمی‌گرداند.
    /// </summary>
    public async Task<CommandItem> ExecuteAsync(CommandItem item, CancellationToken ct = default)
    {
        // علامت‌گذاری به‌عنوان در حال اجرا.
        item.Status = CommandStatus.Running;
        item.StartedAt = DateTimeOffset.UtcNow;

        try
        {
            var mode = (_options.ExecutionMode ?? "Simulation").Trim();
            if (string.Equals(mode, "LocalShell", StringComparison.OrdinalIgnoreCase))
            {
                await ExecuteLocalShellAsync(item, ct);
            }
            else
            {
                await ExecuteSimulationAsync(item, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            item.Status = CommandStatus.Cancelled;
            item.Error = "لغو شد (Cancellation).";
            item.FinishedAt = DateTimeOffset.UtcNow;
            _logger.LogInformation("Command cancelled: {Id}", item.Id);
            throw; // اجازه بده پردازشگر متوقف شود.
        }
        catch (Exception ex)
        {
            item.Status = CommandStatus.Failed;
            item.Error = ex.Message;
            item.FinishedAt = DateTimeOffset.UtcNow;
            _logger.LogError(ex, "Command failed: {Id}", item.Id);
        }

        return item;
    }

    /// <summary>حالت شبیه‌سازی: تأخیر + خروجی ساختگی.</summary>
    private async Task ExecuteSimulationAsync(CommandItem item, CancellationToken ct)
    {
        var delayMs = _options.SimulationDelayMs > 0 ? _options.SimulationDelayMs : 800;
        await Task.Delay(delayMs, ct);

        item.Output = $"[simulated] ran: {item.Text}\nexit 0";
        item.Status = CommandStatus.Succeeded;
        item.FinishedAt = DateTimeOffset.UtcNow;
        _logger.LogDebug("Simulated command done: {Id}", item.Id);
    }

    /// <summary>
    /// حالت پوسته‌ی محلی: فقط اگر توکن اول دستور در AllowList باشد.
    /// </summary>
    private async Task ExecuteLocalShellAsync(CommandItem item, CancellationToken ct)
    {
        var allowList = _options.AllowList ?? Array.Empty<string>();
        var firstToken = item.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstToken))
        {
            item.Status = CommandStatus.Failed;
            item.Error = "دستور خالی است.";
            item.FinishedAt = DateTimeOffset.UtcNow;
            return;
        }

        var allowed = allowList.Any(a => string.Equals(a, firstToken, StringComparison.OrdinalIgnoreCase));
        if (!allowed)
        {
            item.Status = CommandStatus.Failed;
            item.Error = $"دستور مجاز نیست: '{firstToken}'. فقط [{string.Join(", ", allowList)}] قابل اجراست.";
            item.FinishedAt = DateTimeOffset.UtcNow;
            _logger.LogWarning("Rejected (not in allow-list): {Token} (cmd={Text})", firstToken, item.Text);
            return;
        }

        // ── امنیت: بررسی کل رشته‌ی دستور، نه فقط توکن اول ──
        // نویسه‌های خطرناک پوسته ممنوع: زنجیره (;) — pipe (|) — اجرای پس‌زمینه (&) —
        // جایگزینی فرمان ($ و ` ) — گروه‌بندی ( ) — تغییر مسیر (< >) — چندخطی.
        // بدون این بررسی، «echo x; rm -rf ~» از فیلترِ فقط-توکن-اول رد می‌شد!
        var forbidden = new[] { ';', '&', '|', '`', '$', '(', ')', '<', '>', '\n', '\r' };
        var badChar = item.Text.FirstOrDefault(c => forbidden.Contains(c));
        if (badChar != default)
        {
            item.Status = CommandStatus.Failed;
            item.Error = $"نویسه‌ی ممنوع در دستور: '{badChar}'. زنجیره/جایگزینی/تغییرمسیر پوسته مجاز نیست.";
            item.FinishedAt = DateTimeOffset.UtcNow;
            _logger.LogWarning("Rejected (shell metachar): {Char} (cmd={Text})", badChar, item.Text);
            return;
        }

        // بلوک سخت: دستورات مخرب حتی اگر توکن اولشان در AllowList باشد (دستی/تنظیم‌شده اشتباه).
        var hardBlocked = new[]
        {
            "rm", "mkfs", "dd", "shutdown", "reboot", "halt", "poweroff",
            "format", "del", "rd", "rmdir", "mv", "cp", "chmod", "chown", "kill", "killall"
        };
        if (hardBlocked.Contains(firstToken, StringComparer.OrdinalIgnoreCase))
        {
            item.Status = CommandStatus.Failed;
            item.Error = $"دستور '{firstToken}' به‌صورت سخت مسدود شده است (امنیت).";
            item.FinishedAt = DateTimeOffset.UtcNow;
            _logger.LogWarning("Rejected (hard-blocked): {Token} (cmd={Text})", firstToken, item.Text);
            return;
        }
        // مسیرهای والد (traversal) ممنوع.
        if (item.Text.Contains(".."))
        {
            item.Status = CommandStatus.Failed;
            item.Error = "مسیر «..» در دستور مجاز نیست.";
            item.FinishedAt = DateTimeOffset.UtcNow;
            return;
        }

        using var proc = new Process();
        proc.StartInfo = new ProcessStartInfo
        {
            // sh -c "<text>" روی لینوکس/مک، cmd /c "<text>" روی ویندوز.
            FileName = _isWindows ? "cmd" : "sh",
            Arguments = _isWindows ? $"/c {item.Text}" : $"-c \"{item.Text.Replace("\"", "\\\"")}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        proc.OutputDataReceived += (_, e) => { if (e.Data is not null) stdout.AppendLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data is not null) stderr.AppendLine(e.Data); };

        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        await proc.WaitForExitAsync(ct);

        item.Output = stdout.ToString().TrimEnd();
        item.Error = stderr.Length > 0 ? stderr.ToString().TrimEnd() : null;
        item.Status = proc.ExitCode == 0 ? CommandStatus.Succeeded : CommandStatus.Failed;
        if (item.Status == CommandStatus.Failed && string.IsNullOrEmpty(item.Error))
            item.Error = $"exit code {proc.ExitCode}";
        item.FinishedAt = DateTimeOffset.UtcNow;
        _logger.LogInformation("Shell command done: {Id} exit={Exit}", item.Id, proc.ExitCode);
    }
}
