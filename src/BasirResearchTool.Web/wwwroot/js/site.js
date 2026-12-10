/* =====================================================================
 * ابزار پژوهشی بصیر — منطق سمت کلاینت پل دوسویه (SignalR)
 * ---------------------------------------------------------------------
 * اتصال به هاب /bridge، دریافت بلادرنگ به‌روزرسانی‌ها و فراخوانی متدهای هاب.
 * کامنت‌ها به فارسی و انگلیسی.
 * Bridge client logic: connect to /bridge hub, receive realtime updates,
 * invoke hub methods for connect / command / goal.
 * ===================================================================== */

(function () {
    "use strict";

    // پیکربندی سراسری // global config
    const HUB_URL = "/bridge";

    // وضعیت اتصال SignalR
    let connection = null;
    let isSystem = false;       // آیا این کلاینت نقش «سیستم» دارد؟
    let viewerConnected = false;

    // ===== نمایشگرهای DOM =====
    const $ = (id) => document.getElementById(id);
    const globalDot = $("globalDot");
    const globalLabel = $("globalLabel");
    const globalStatus = $("globalStatus");

    /**
     * ساخت اتصال SignalR با retry خودکار.
     * Build the SignalR connection with automatic reconnect.
     */
    function buildConnection() {
        if (typeof signalR === "undefined") {
            console.error("[basir] signalr library not loaded. CDN may be blocked.");
            setGlobalStatus(false, "کتابخانه SignalR بارگذاری نشد");
            return null;
        }
        const conn = new signalR.HubConnectionBuilder()
            .withUrl(HUB_URL)
            .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
            .configureLogging(signalR.LogLevel.Information)
            .build();
        return conn;
    }

    /**
     * ثبت هندلرهای رویداد دریافتی از هاب.
     * Register inbound hub event handlers.
     */
    function registerHandlers(conn) {
        // سیستم متصل شد // system came online
        conn.on("SystemConnected", (info) => {
            setGlobalStatus(true, "سیستم متصل");
            appendNotice("سیستم متصل شد" + (info && info.label ? " — " + info.label : ""));
        });

        // تغییر وضعیت اتصال // connection state changed
        conn.on("ConnectionStateChanged", (payload) => {
            const p = payload || {};
            setGlobalStatus(!!p.isSystemConnected,
                p.isSystemConnected ? "سیستم متصل" : "سیستم قطع");
        });

        // به‌روزرسانی وضعیت یک دستور // command status update
        conn.on("CommandUpdated", (dto) => {
            renderCommand(dto);
        });

        // همگام‌سازی اولیه‌ی دستورات // initial sync (snapshot)
        conn.on("SyncCommands", (list) => {
            renderCommandList(list || []);
        });

        // به‌روزرسانی/ایجاد هدف // goal update
        conn.on("GoalUpdated", (payload) => {
            // صفحه‌ی Goals خودش بعد از POST رفرش می‌شود؛ اینجا فقط اعلان می‌گذاریم.
            if (payload && payload.goal && payload.goal.title) {
                appendNotice("هدف به‌روز شد: " + payload.goal.title);
            }
        });
        conn.on("GoalDeclared", (goal) => {
            if (goal && goal.title) appendNotice("هدف اعلام شد: " + goal.title);
        });

        // همگام‌سازی اولیه‌ی اهداف
        conn.on("SyncGoals", (list) => {
            // اختیاری: نمایش شمارش اهداف
        });

        // اعلان خام // raw notice
        conn.on("Notice", (msg) => appendNotice(msg));
    }

    /**
     * شروع اتصال. در صورت شکال retry می‌کنیم.
     * Start the connection with retry.
     */
    async function start() {
        if (!connection) return;
        try {
            await connection.start();
            viewerConnected = true;
            setGlobalStatus(connection.state === "Connected" ? null : false, "بیننده متصل");
            // درخواست همگام‌سازی اولیه // request initial sync
            try { await connection.invoke("SyncAll"); } catch (e) { /* ignore */ }
        } catch (err) {
            viewerConnected = false;
            console.warn("[basir] connect failed, retrying...", err);
            setTimeout(start, 3000);
        }
    }

    /**
     * راه‌اندازی کامل کلاینت پل.
     * Wire everything up on page load.
     */
    function init() {
        connection = buildConnection();
        if (!connection) return;
        registerHandlers(connection);

        // بازاتصال خودکار
        connection.onreconnecting(() => setGlobalStatus(false, "در حال بازاتصال…"));
        connection.onreconnected(async () => {
            setGlobalStatus(null, "باز متصل شد");
            try { await connection.invoke("SyncAll"); } catch (e) { /* ignore */ }
        });
        connection.onclose(() => {
            viewerConnected = false;
            setGlobalStatus(false, "اتصال بسته شد");
            setTimeout(start, 3000);
        });

        start();
        wirePageActions();
    }

    // =================================================================
    // فراخوانی‌های هاب از سمت کلاینت // Hub invocations
    // =================================================================

    /**
     * اتصال این کلاینت به‌عنوان «سیستم».
     * Connect this client as the "system" role.
     */
    async function connectSystem(label) {
        if (!connection || connection.state !== "Connected") {
            appendNotice("ابتدا باید اتصال SignalR برقرار شود.");
            return false;
        }
        try {
            await connection.invoke("ConnectSystem", label || null);
            isSystem = true;
            return true;
        } catch (err) {
            console.error("[basir] ConnectSystem failed", err);
            appendNotice("خطا در اتصال به سیستم: " + (err.message || err));
            return false;
        }
    }

    /**
     * ارسال یک دستور به صف از طریق هاب (منبع GoalsPage).
     * Submit a command via the hub (source = GoalsPage).
     */
    async function submitCommand(text, goalId) {
        if (!connection || connection.state !== "Connected") {
            appendNotice("ابتدا باید اتصال SignalR برقرار شود.");
            return null;
        }
        try {
            const id = await connection.invoke("SubmitCommand", text, goalId || null);
            return id;
        } catch (err) {
            console.error("[basir] SubmitCommand failed", err);
            appendNotice("خطا در ارسال دستور: " + (err.message || err));
            return null;
        }
    }

    /**
     * اعلام یک هدف پژوهشی از طریق هاب.
     * Declare a research goal via the hub.
     */
    async function declareGoal(title, description) {
        if (!connection || connection.state !== "Connected") {
            appendNotice("ابتدا باید اتصال SignalR برقرار شود.");
            return null;
        }
        try {
            const id = await connection.invoke("DeclareGoal", title, description || null);
            return id;
        } catch (err) {
            console.error("[basir] DeclareGoal failed", err);
            appendNotice("خطا در ثبت هدف: " + (err.message || err));
            return null;
        }
    }

    /**
     * درخواست همگام‌سازی کامل از هاب.
     * Request full sync from the hub.
     */
    async function syncAll() {
        if (!connection || connection.state !== "Connected") return;
        try { await connection.invoke("SyncAll"); } catch (e) { /* ignore */ }
    }

    // =================================================================
    // رندر DOM // DOM rendering
    // =================================================================

    function setGlobalStatus(on, label) {
        if (globalLabel) globalLabel.textContent = label || "—";
        if (globalStatus) globalStatus.classList.toggle("is-on", on === true);
        if (globalDot) {
            globalDot.style.background = on === null
                ? "var(--brand-400)"
                : (on ? "var(--st-succeeded)" : "var(--st-queued)");
        }
        // آپدیت صفحه‌ی اتصال
        const cdot = $("connectDot");
        const ctext = $("connectText");
        if (cdot && ctext) {
            ctext.textContent = on === true ? "این کلاینت متصل است (سیستم)" : (label || "وضع: بررسی…");
            const card = cdot.closest(".connect-card__status");
            if (card) card.classList.toggle("is-on", on === true);
        }
    }

    /**
     * رندر یا به‌روزرسانی یک ردیف دستور در DOM (در هر فهرستی که موجود باشد).
     * Render or update a single command row in any visible list.
     */
    function renderCommand(dto) {
        const lists = [
            document.getElementById("allCommands"),
            document.getElementById("recentCommands")
        ].filter(Boolean);

        lists.forEach((list) => {
            const existing = list.querySelector('.cmd-row[data-id="' + dto.id + '"]');
            const row = commandRow(dto);
            if (existing) {
                existing.replaceWith(row);
            } else {
                list.prepend(row);
                // محدودسازی تعداد برای داشبورد اخیر
                if (list.id === "recentCommands" && list.children.length > 8) {
                    list.removeChild(list.lastElementChild);
                }
            }
        });
    }

    function commandRow(dto) {
        const div = document.createElement("div");
        div.className = "cmd-row";
        div.setAttribute("data-id", dto.id);
        const status = (dto.status || "").toLowerCase();
        div.innerHTML =
            '<span class="badge badge--' + status + '">' + escapeHtml(dto.status || "") + '</span>' +
            '<code class="cmd-row__text">' + escapeHtml(dto.text || "") + '</code>' +
            '<span class="muted cmd-row__time">' + formatTime(dto.queuedAt) + '</span>';
        return div;
    }

    function renderCommandList(list) {
        const list_el = document.getElementById("allCommands") || document.getElementById("recentCommands");
        if (!list_el) return;
        list_el.innerHTML = "";
        list.forEach((dto) => list_el.appendChild(commandRow(dto)));
    }

    function appendNotice(msg) {
        // اعلان‌ها را در یک نوار پایین صفحه‌ی فعلی نشان می‌دهیم (best-effort)
        let host = document.getElementById("noticeHost");
        if (!host) {
            host = document.createElement("div");
            host.id = "noticeHost";
            host.style.cssText =
                "position:fixed;inset-inline-end:16px;bottom:16px;max-width:360px;" +
                "display:flex;flex-direction:column;gap:8px;z-index:50;";
            document.body.appendChild(host);
        }
        const n = document.createElement("div");
        n.className = "notice";
        n.textContent = msg;
        host.appendChild(n);
        setTimeout(() => { n.remove(); }, 5000);
    }

    // =================================================================
    // اتصال دکمه‌های صفحه // wire page-specific buttons
    // =================================================================
    function wirePageActions() {
        // صفحه‌ی اتصال
        const connectBtn = $("connectBtn");
        const disconnectBtn = $("disconnectBtn");
        const labelInput = $("labelInput");
        if (connectBtn) {
            connectBtn.addEventListener("click", async () => {
                const label = labelInput ? labelInput.value : null;
                connectBtn.disabled = true;
                const ok = await connectSystem(label);
                connectBtn.disabled = false;
                if (ok && disconnectBtn) disconnectBtn.disabled = false;
            });
        }

        // صفحه‌ی دستورات: فرم اگر جاوااسکریپت فعال باشد از طریق هاب می‌فرستیم،
        // در غیر این صورت فرم به‌صورت POST معمولی کار می‌کند.
        const cmdForm = document.querySelector("form[method='post']");
        // به‌جای ربودن همه‌ی فرم‌ها، فقط اگر دکمه‌ی مشخصی باشد مداخله می‌کنیم.
    }

    // ===== helperها =====
    function escapeHtml(s) {
        return String(s).replace(/[&<>"']/g, (c) => ({
            "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
        }[c]));
    }
    function formatTime(iso) {
        if (!iso) return "";
        try {
            const d = new Date(iso);
            return d.toLocaleTimeString("fa-IR", { hour: "2-digit", minute: "2-digit", second: "2-digit" });
        } catch { return ""; }
    }

    // ===== API عمومی برای کنسول/دباگ =====
    window.Basir = {
        connectSystem,
        submitCommand,
        declareGoal,
        syncAll,
        getConnection: () => connection
    };

    // ===== شروع خودکار =====
    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
})();
