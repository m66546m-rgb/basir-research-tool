#!/usr/bin/env bash
# ============================================================
#  sync-watch.sh — نگهبان همگامِ «ابزار پژوهشی بصیر»
#
#  هر تغییری که در سندباکس روی پروژه‌ی ماژولار دات‌نتی داده شود،
#  خودکار: نسخه (semver patch) را بالا می‌برد، commit می‌کند،
#  tag می‌زند و به origin/main پوش می‌کند.
#
#  خروجی (یک‌خطی):
#    no-changes            → چیزی برای همگام‌سازی نبود
#    synced v0.1.3: ...    → همگام شد + نسخه + خلاصه
#    push-failed: ...      → خطا در push
# ============================================================
set -euo pipefail

REPO="/home/z/my-project/basir-research-tool"
cd "$REPO"

# ۱) آیا تغییری هست؟
if [ -z "$(git status --porcelain)" ]; then
  echo "no-changes"
  exit 0
fi

# ۲) محاسبه‌ی نسخه‌ی بعدی (patch bump از آخرین tag)
latest_tag=$(git describe --tags --abbrev=0 2>/dev/null || echo "")
maj=0; min=1; pat=0
if [ -n "$latest_tag" ]; then
  base="${latest_tag#v}"
  IFS='.' read -r maj min pat <<< "$base"
  maj="${maj:-0}"; min="${min:-0}"; pat="${pat:-0}"
fi
pat=$((pat + 1))
next="v${maj}.${min}.${pat}"
# اگر آن نسخه از قبل موجود بود، یک‌تا بالا برو
while git rev-parse "$next" >/dev/null 2>&1; do
  pat=$((pat + 1))
  next="v${maj}.${min}.${pat}"
done

# ۳) stage + خلاصه‌ی تغییرات
git add -A
summary=$(git diff --cached --stat | tail -1 | sed 's/^ *//' || echo "multiple files")

# ۴) commit + tag
git commit -m "chore(${next}): auto-sync from sandbox

${summary}" >/dev/null
git tag "$next" >/dev/null 2>&1 || true

# ۵) push (commits + tag)
pushlog="/tmp/basir-sync-push.log"
if git push origin main >"$pushlog" 2>&1; then
  git push origin "$next" >>"$pushlog" 2>&1 || true
  echo "synced ${next}: ${summary}"
else
  echo "push-failed: $(tail -1 "$pushlog")"
  exit 1
fi
