#!/usr/bin/env bash
# On-demand smoke route (Linux, needs Xvfb), not part of CI: drives the real scenes with the dev
# driver and asserts on the final scene and state. Fixtures in tests/smoke/ never write the save.
#  1. Kissa Mori with the stove open and loaded: go to the Stove wall, pick the matchbox, use it
#     on the firebox, talk through to the Ending; expects the end card and the `ended` flag.
#  2. An ended save: entering the world shows the end card again.
#  3. The night lane: from the street he goes down the lane and stands in the shrine strip.
#  4. Down the lane and back, then east under the open bridge (Guts 2): the first-walk line plays
#     and sets `underpass_walked`, and he ends clear of the deck (X 23 to 27) on the far side.
#     A failed lane leaves him walking in the shrine strip, so this fails too.
#  5. Kissa Mori in Japanese and in Traditional Chinese: the frame's key hint shows translated and
#     the opening line, not translated yet (HPA-1294), falls back to English. The dev driver prints
#     each shown label as "Text: ...".
#  6. The prologue: he walks east in the T-shirt until the closed lane ends the night, and wakes in
#     his room on Day 1 with the goal "Find a winter coat".
#  7. The first shift: Work at Kissa Mori plays the story scene once and sets `first_shift`.
#  8. The coat sale: with the pay in hand, the Winter Gear counter sells him the coat.
#  9. The free evening: with the coat, the bed opens Night 1.
# Click positions are in the 1280x720 viewport; move them if the close-up layout changes.
set -uo pipefail
cd "$(dirname "$0")/.."
out=$(mktemp -d)
fail=0

run() { # name, expected scene, expected flag, shot args...
  local name=$1 scene=$2 flag=$3; shift 3
  local log status
  log=$(SHOT_SIZE=1280x720 scripts/shot.sh "$out/$name.png" "$@" 2>&1); status=$?
  if [ $status -eq 0 ] && grep -q "^Scene: $scene$" <<<"$log" && grep -q "^State: .*\"$flag\"" <<<"$log"; then
    echo "PASS $name"
  else
    echo "FAIL $name (exit $status; wanted $scene with $flag)"; grep -E "^(Scene|State):" <<<"$log"; fail=1
  fi
}

run_x() { # name, lowest X, highest X, expected flag ("" for none), shot args...
  local name=$1 lo=$2 hi=$3 flag=$4; shift 4
  local log status x
  log=$(SHOT_SIZE=1280x720 scripts/shot.sh "$out/$name.png" "$@" 2>&1); status=$?
  x=$(sed -n 's/^Player at (\([^,]*\),.*/\1/p' <<<"$log" | tail -1)
  if [ $status -eq 0 ] && [ -n "$x" ] && awk -v x="$x" -v lo="$lo" -v hi="$hi" 'BEGIN { exit !(x + 0 >= lo && x + 0 <= hi) }' \
    && { [ -z "$flag" ] || grep -q "^State: .*\"$flag\"" <<<"$log"; }; then
    echo "PASS $name"
  else
    echo "FAIL $name (exit $status; wanted X in $lo..$hi${flag:+ with $flag}, got ${x:-no player})"; grep -E "^State:" <<<"$log"; fail=1
  fi
}

run cafe_to_ending res://ui/ending/end_card.tscn ended \
  res://night/snow_area/snow_area.tscn 900 --state="$PWD/tests/smoke/cafe_stove_ready.json" \
  --open=res://puzzles/cafe/cafe.tscn --talk --click=1232,320@80 --click=486,652@100 --click=647,420@115
run ended_save res://ui/ending/end_card.tscn ended \
  "" 60 --state="$PWD/tests/smoke/ended.json"

night=res://night/snow_area/snow_area.tscn
run_x lane_to_shrine 185 215 "" \
  $night 150 --state="$PWD/tests/smoke/night_lane.json" --at=9,-1 --tap=interact@10
run_x lane_back_and_under_the_bridge 28 40 underpass_walked \
  $night 700 --state="$PWD/tests/smoke/night_lane.json" --at=9,-1 --tap=interact@10 --tap=interact@130 \
  --hold=move_right@220-680 --talk

run_text() { # name, two texts that must show, shot args...
  local name=$1 a=$2 b=$3; shift 3
  local log status
  log=$(SHOT_SIZE=1280x720 scripts/shot.sh "$out/$name.png" "$@" 2>&1); status=$?
  if [ $status -eq 0 ] && grep -qxF "Text: $a" <<<"$log" && grep -qxF "Text: $b" <<<"$log"; then
    echo "PASS $name"
  else
    echo "FAIL $name (exit $status; wanted \"$a\" and \"$b\" on screen)"; grep "^Text:" <<<"$log"; fail=1
  fi
}

cafe=(res://night/snow_area/snow_area.tscn 80 --state="$PWD/tests/smoke/night_lane.json" --open=res://puzzles/cafe/cafe.tscn)
for lang in ja zh_Hant; do
  case $lang in ja) next="次へ" ;; zh_Hant) next="繼續" ;; esac
  run_text "cafe_in_$lang" "$next" "The bell over the door rings as you step inside." "${cafe[@]}" --lang=$lang
done

day=res://day/locations/arcade.tscn
run prologue_to_morning res://day/apartment/apartment.tscn "Find a winter coat" \
  $night 1900 --state="$PWD/tests/smoke/prologue.json" --talk --hold=move_right@440-1400
run first_shift $day first_shift \
  $day 1500 --state="$PWD/tests/smoke/day1_afternoon.json" --at=-1.6,-0.6 --tap=interact@20 --tap=interact@50 --talk
run coat_sale $day down_coat \
  $day 500 --state="$PWD/tests/smoke/day1_paid.json" --at=6,-0.6 --tap=interact@20 --talk
run evening_to_night_one $night Night \
  res://day/apartment/apartment.tscn 400 --state="$PWD/tests/smoke/day1_evening.json" --at=-3.6,-0.6 --tap=interact@20 --talk

rm -rf "$out"
exit $fail
