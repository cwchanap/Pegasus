#!/bin/sh
# usage: art/raw/hpa-1297/run.sh <job> <try>
#   jobs with a prompts/<job>.refs file read their reference images from it; others: master_sheet | master_sheet_fix | master_sheet_fix2 | counter | master_neutral | master_neutral_extend   (see prompts/<job>.txt)
# Run it from anywhere inside the repo; needs codex on PATH.
set -e
DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$DIR/../../.." && pwd)"
JOB="$1"; N="${2:-1}"
REL="art/raw/hpa-1297"
OUT="$REL/out/${JOB}_t${N}.png"
mkdir -p "$DIR/out"
GUIDE="$REL/inputs/ref_counter_16x9.png"
SHEET="${SHEET:-$REL/inputs/master_sheet.png}"
if [ -f "$DIR/prompts/$JOB.refs" ]; then
  REFS=""
  while read -r r; do [ -n "$r" ] && REFS="$REFS -i $ROOT/$r"; done < "$DIR/prompts/$JOB.refs"
else
case "$JOB" in
  master_sheet) REFS="-i $ROOT/art/style/aoi_sheet.png -i $ROOT/art/style/kenta_sheet.png" ;;
  counter) REFS="-i $ROOT/$GUIDE -i $ROOT/content/art/fronts/kissa_mori_summer.png" ;;
  master_sheet_fix) REFS="-i $ROOT/$SHEET -i $ROOT/art/style/aoi_sheet.png" ;;
  master_sheet_fix2) REFS="-i $ROOT/$SHEET -i $ROOT/$REL/inputs/master_sheet_fix_try1.png" ;;
  master_neutral_extend) REFS="-i $ROOT/$SHEET -i $ROOT/$REL/inputs/master_neutral_t2_padded.png -i $ROOT/content/characters/aoi_portrait_neutral.png" ;;
  master_neutral) REFS="-i $ROOT/$SHEET -i $ROOT/content/characters/aoi_portrait_neutral.png" ;;
  *) echo "unknown job $JOB"; exit 1 ;;
esac
fi
sed -e "s#@OUT@#$OUT#g" -e "s#@GUIDE@#$GUIDE#g" -e "s#@SHEET@#$SHEET#g" "$DIR/prompts/$JOB.txt" > "$DIR/out/${JOB}_t${N}.prompt.txt"
codex exec --model gpt-6-luna -c model_reasoning_effort=xhigh -s workspace-write -C "$ROOT" $REFS -o "$DIR/out/${JOB}_t${N}.last.txt" - < "$DIR/out/${JOB}_t${N}.prompt.txt"
echo "saved: $ROOT/$OUT"
python3 -c "from PIL import Image; print(Image.open('$ROOT/$OUT').size)" 2>/dev/null || file "$ROOT/$OUT"
