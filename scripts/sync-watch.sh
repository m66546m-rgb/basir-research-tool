#!/usr/bin/env bash
# ============================================================
#  sync-watch.sh v2 — نگهبان همگامِ «ابزار پژوهشی بصیر» (با دروازه‌ی پایداری)
#
#  رفتار:
#   • اگر تغییری نبود → no-changes
#   • اگر تغییر بود، دروازه‌ی امنیت اجرا می‌شود:
#       g1) نشت توکن (ghp_...) → مسدود
#       g2) حذف فایل حیاتی (Program.cs, *.csproj, BridgeHub, ConnectionManager,
#           CommandQueue, CommandExecutor, GoalsService, .sln, README.md) → مسدود
#       g3) شکستن آستانه‌ی ساختار (csproj≥2, cshtml≥5, cs≥20, Modules/≥20,
#           Pages/≥8, docs/≥3) → مسدود
#       g4) بالانس‌نبودن آکولاد در .cs/.cshtml تغییریافته → هشدار (نرم)
#   • اگر دروازه رد شد → patch bump + commit + tag + push به origin/main
#   • اگر مسدود شد → چیزي commit/push نمی‌شود؛ working tree نگه داشته می‌شود
#     تا کاربر اصلاح کند؛ main پایدار می‌ماند.
#
#  خروجی یک‌خطی:
#    no-changes
#    synced v0.1.3: ...
#    BLOCKED:<reason>
#    push-failed: ...
# ============================================================
set -euo pipefail

REPO="/home/z/my-project/basir-research-tool"
cd "$REPO"

# ۱) تغییری هست؟
if [ -z "$(git status --porcelain)" ]; then
  echo "no-changes"
  exit 0
fi

# ۲) stage همه
git add -A

# ─── دروازه‌ی پایداری ───
block=""

# g1) نشت توکن
if git diff --cached | rg -q 'ghp_[A-Za-z0-9]{20,}'; then
  block="token-leak"
fi

# g2) حذف فایل حیاتی
critical='Program\.cs$|\.csproj$|BridgeHub\.cs$|ConnectionManager\.cs$|CommandQueue\.cs$|CommandExecutor\.cs$|GoalsService\.cs$|\.sln$|README\.md$'
deleted=$(git diff --cached --name-status | rg '^D' | cut -f2 || true)
if echo "$deleted" | rg -q "$critical"; then
  block="${block:+$block;}critical-file-deleted"
fi

# g3) آستانه‌های ساختار (روی کل درخت tracked)
csproj=$(git ls-files '*.csproj' | wc -l)
cshtml=$(git ls-files '*.cshtml' | wc -l)
cs=$(git ls-files '*.cs' | wc -l)
modules=$(git ls-files | rg -c '/Modules/' || true)
pages=$(git ls-files | rg -c '/Pages/' || true)
docs=$(git ls-files | rg -c '^docs/' || true)
if [ "$csproj" -lt 2 ] || [ "$cshtml" -lt 5 ] || [ "$cs" -lt 20 ] || [ "$modules" -lt 20 ] || [ "$pages" -lt 8 ] || [ "$docs" -lt 3 ]; then
  block="${block:+$block;}structure-broken(csproj=$csproj,cshtml=$cshtml,cs=$cs,mod=$modules,pages=$pages,docs=$docs)"
fi

# g4) بالانس آکولاد در .cs/.cshtml تغییریافته (نرم: فقط هشدار، مسدود نمی‌کند)
warn=""
for f in $(git diff --cached --name-only -- '*.cs' '*.cshtml'); do
  [ -f "$f" ] || continue
  o=$(tr -cd '{' < "$f" | wc -c)
  c=$(tr -cd '}' < "$f" | wc -c)
  if [ "$o" -ne "$c" ]; then
    warn="${warn:+$warn,}${f}:${o}!=${c}"
  fi
done

if [ -n "$block" ]; then
  # unstage ولی working tree را نگه دار تا کاربر اصلاح کند
  git reset -q
  echo "BLOCKED:$block${warn:+ | brace-warn:$warn}"
  exit 2
fi

# ۳) نسخه‌ی بعدی (patch bump از آخرین tag)
latest_tag=$(git describe --tags --abbrev=0 2>/dev/null || echo "")
maj=0; min=1; pat=0
if [ -n "$latest_tag" ]; then
  base="${latest_tag#v}"
  IFS='.' read -r maj min pat <<< "$base"
  maj="${maj:-0}"; min="${min:-0}"; pat="${pat:-0}"
fi
pat=$((pat + 1))
next="v${maj}.${min}.${pat}"
while git rev-parse "$next" >/dev/null 2>&1; do
  pat=$((pat + 1))
  next="v${maj}.${min}.${pat}"
done

# ۴) commit + tag
summary=$(git diff --cached --stat | tail -1 | sed 's/^ *//' || echo "multiple files")
git commit -m "chore(${next}): auto-sync from sandbox

${summary}${warn:+

brace-warn: $warn}" >/dev/null
git tag "$next" >/dev/null 2>&1 || true

# ۵) push (commits + tag)
pushlog="/tmp/basir-sync-push.log"
if git push origin main >"$pushlog" 2>&1; then
  git push origin "$next" >>"$pushlog" 2>&1 || true
  echo "synced ${next}: ${summary}${warn:+ | brace-warn}"
else
  # push نشد → commit را برگردان تا main محلی هم پایدار بماند
  git reset -q --hard HEAD~1 >/dev/null 2>&1 || true
  git tag -d "$next" >/dev/null 2>&1 || true
  echo "push-failed: $(tail -1 "$pushlog")"
  exit 1
fi
