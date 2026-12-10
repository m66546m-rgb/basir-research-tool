# پل دوسویه (Bridge) — ابزار پژوهشی بصیر

> **هدف**: یک مسیر یکپارچه برای اجرای دستورات از هر دو منبع — سمت «چت/دستیار» و سمت
> «رابط وب/صفحه‌ی هدف» — با **پخش بلادرنگ نتیجه به همه‌ی طرف‌ها**.

## نقش‌ها

- **سمت چت**: هر کلاینت/دستیاری که می‌خواهد دستور بفرستد. از طریق `POST /api/command`.
- **سمت وب**: مرورگر کاربر پژوهشگر. از طریق هاب SignalR (`SubmitCommand`) یا فرم صفحه‌ی `/Commands`.
- **سیستم**: کلاینتی که «دکمه‌ی اتصال به سیستم» را زده و در نقش `System` در `IConnectionManager` ثبت شده.
- **بیننده**: کلاینتی که فقط داشبورد را می‌بیند (`Viewer`).

## اجزای درگیر

| جزء | محل | نقش |
|-----|-----|-----|
| `BridgeHub` | `Web/Modules/RealTime` | هاب مرکزی؛ متدهای `ConnectSystem`, `SubmitCommand`, `DeclareGoal`, `SyncAll`. |
| `ICommandQueue` / `CommandQueue` | `Web/Modules/Commanding` | صف مرکزی + لوله‌ی Channel برای پردازشگر. |
| `CommandQueueProcessor` | `Web/Modules/Commanding` | `BackgroundService` که از Channel می‌خواند و `CommandExecutor` را فراخوانی می‌کند. |
| `CommandExecutor` | `Web/Modules/Commanding` | اجرای واقعی (Simulation یا LocalShell با allow-list). |
| `IBridgeBroadcaster` / `BridgeBroadcaster` | `Core` / `RealTime` | پخش به‌روزرسانی به همه‌ی کلاینت‌های SignalR. |
| `IConnectionManager` | `Web/Modules/Connection` | ردیابی نقش‌های System/Viewer. |
| `IGoalService` | `Web/Modules/Goals` | ثبت/مدیریت اهداف پژوهشی. |

## جریان اجرا (sequence)

### ثبت دستور از سمت چت (POST /api/command)

```
[Chat/Assistant] --POST /api/command {text, goalId}--> [Web API Endpoint]
                                                            │
                                                            ▼
                                                CommandQueue.Enqueue(text, Chat, goalId)
                                                            │  (item.Status = Queued, write to Channel)
                                                            ▼
                                            [CommandQueueProcessor] (reads from Channel)
                                                            │
                                                            ▼
                                          CommandExecutor.ExecuteAsync(item)
                                                            │  (Simulation or LocalShell)
                                                            ▼
                                            item.Status = Succeeded/Failed, Output set
                                                            │
                                                            ▼
                                       IBridgeBroadcaster.BroadcastCommandUpdateAsync(dto)
                                                            │
                                                            ▼
                                       BridgeHub -> Clients.All.SendAsync("CommandUpdated", dto)
                                                            │
                                                            ▼
                                       [All viewers + chat clients receive update]
```

### ثبت دستور از سمت وب (SignalR)

```
[Browser] --hub.invoke("SubmitCommand", text, goalId)--> [BridgeHub]
                                                            │
                                                            ▼
                                                CommandQueue.Enqueue(text, GoalsPage, goalId)
                                                            │  (same pipeline as above)
                                                            ▼
                                            [CommandQueueProcessor] -> [Executor] -> [Broadcast]
                                                            │
                                                            ▼
                                       [All clients (including the originating browser) get CommandUpdated]
```

### اتصال سیستم

```
[Browser clicks "اتصال به سیستم"]
        │ hub.invoke("ConnectSystem", label)
        ▼
[BridgeHub.ConnectSystem]
        │ IConnectionManager.RegisterSystem(connId, label)
        │ Clients.All.SendAsync("SystemConnected", info)
        ▼
[All clients update global status pill]
```

## نمودار Mercure/Mermaid

```mermaid
sequenceDiagram
    participant Chat as سمت چت (POST /api/command)
    participant Hub as BridgeHub (/bridge)
    participant Queue as CommandQueue
    participant Proc as CommandQueueProcessor
    participant Exec as CommandExecutor
    participant Broad as IBridgeBroadcaster
    participant Clients as همه‌ی کلاینت‌ها

    Chat->>Queue: Enqueue(text, Chat, goalId)
    Note over Queue: Status=Queued<br/>write to Channel
    Proc->>Queue: ReadAllAsync (from Channel)
    Proc->>Broad: BroadcastCommandUpdate(Running)
    Broad->>Clients: "CommandUpdated" (Running)
    Proc->>Exec: ExecuteAsync(item)
    Exec->>Exec: Simulation or LocalShell(allow-list)
    Exec-->>Proc: item.Status=Succeeded/Failed
    Proc->>Broad: BroadcastCommandUpdate(final)
    Broad->>Clients: "CommandUpdated" (final)

    Hub->>Queue: Enqueue(text, GoalsPage, goalId)
    Note over Queue: همان خط لوله بالا اجرا می‌شود
```

## رویدادهای کلاینت

| رویداد (Hub → Client) | بار (payload) | کاربرد |
|----------------------|---------------|--------|
| `SystemConnected` | `ConnectionInfo` | سیستم متصل شد؛ آپدیت نشانگر وضعیت. |
| `ConnectionStateChanged` | `ConnectionStatusDto` | تغییر کلی وضعیت اتصال. |
| `CommandUpdated` | `CommandDto` | به‌روزرسانی یک ردیف دستور در داشبورد. |
| `SyncCommands` | `CommandDto[]` | snapshot اولیه برای همگام‌سازی. |
| `GoalDeclared` | `Goal` | هدف جدید از هاب اعلام شد. |
| `GoalUpdated` | `{kind, goal}` | به‌روزرسانی هدف (مثلاً از POST صفحه‌ی Goals). |
| `Notice` | `string` | اعلان خام. |

## متدهای کلاینت → Hub

| متد | آرگومان‌ها | کاربرد |
|-----|-----------|--------|
| `ConnectSystem(label?)` | `string?` | این کلاینت را به‌عنوان «سیستم» ثبت کن. |
| `SubmitCommand(text, goalId?)` | `string, Guid?` | یک دستور در صف بگذار (منبع GoalsPage). |
| `DeclareGoal(title, description?)` | `string, string?` | یک هدف پژوهشی اعلام کن. |
| `SyncAll()` | — | snapshot دستورات و اهداف را درخواست کن. |
