#!/usr/bin/env bash
# On-demand smoke route (Linux, needs Xvfb and jq), not part of CI: drives the real scenes with the
# dev driver and asserts on the final scene and state (a jq test on the state the driver prints, with
# flag("x") and item("x") for the lists). Fixtures in tests/smoke/ never write the save.
#  1. Kissa Mori with the stove open and loaded: go to the Stove wall, pick the matchbox, use it
#     on the firebox, talk through to the Ending; expects the end card and the `ended` flag.
#  2. An ended save: entering the world shows the end card again.
#  3. The night lane: from the street he goes down the lane and stands in the shrine strip.
#  4. Down the lane and back, then east under the open bridge (Guts 2): the first-walk line plays
#     and sets `underpass_walked`, and he ends clear of the deck (X 23 to 27) on the far side.
#     A failed lane leaves him walking in the shrine strip, so this fails too.
#  5. Kissa Mori in Japanese and in Traditional Chinese: the frame's key hint and the opening line
#     show translated. The dev driver prints each shown label as "Text: ...".
#  6. The prologue: he walks east in the T-shirt until the closed lane ends the night, and wakes in
#     his room on Day 1 Afternoon with ¥3,000 and the goal "Find a winter coat".
#  7. The first shift: Work at Kissa Mori plays the story scene, sets `first_shift` and the next goal,
#     then pays ¥5,000 and spends the afternoon (Evening, ¥8,000).
#  8. The coat sale: with the pay in hand, the Winter Gear counter sells him the coat (¥200 left,
#     the coat owned, the goal cleared).
#  9. The whole Day 1 mission in both orders, each ending on the sale: the window, the counter (price
#     held), the shift, the counter again; and the shift, the window (Kenta knows about the job), the
#     counter (it sells at once). The flags' order shows the visits happened in that order.
# 10. Kenta's window while the box is busy: a locked line is up when he stands in the window, and
#     Kenta's meeting plays once it closes (it was marked seen and skipped before).
# 11. The free evening: with the coat, the bed opens Night 1.
# 12. Night 1 with E pressed every 20 frames through its opening lines and on: the opening ended, his
#     hands are free and he started clear of the home door, so the night is still on (he used to wake
#     on Day 2). The same on the prologue night: its opening is talked through, then E every 20 frames.
# Click positions are in the 1280x720 viewport; move them if the close-up layout changes.
set -uo pipefail
cd "$(dirname "$0")/.."
out=$(mktemp -d)
fail=0

run() { # name, expected scene, jq test on the final state, shot args...; PLAYED=Node also wants that conversation ended and his hands free
  local name=$1 scene=$2 want=$3; shift 3
  local log status state
  log=$(SHOT_SIZE=1280x720 scripts/shot.sh "$out/$name.png" "$@" 2>&1); status=$?
  state=$(sed -n 's/^State: //p' <<<"$log" | tail -1)
  if [ $status -eq 0 ] && grep -q "^Scene: $scene$" <<<"$log" \
    && { [ -z "${PLAYED:-}" ] || { grep -qx "Finished: $PLAYED" <<<"$log" && grep -qx "Input: free" <<<"$log"; }; } \
    && jq -e "def flag(\$f): any(.Flags[]; . == \$f); def item(\$i): any(.Items[]; . == \$i); $want" <<<"$state" >/dev/null 2>&1; then
    echo "PASS $name"
  else
    echo "FAIL $name (exit $status; wanted $scene with $want${PLAYED:+ after $PLAYED, hands free})"; grep -E "^(Scene|Input|Finished|State):" <<<"$log"; fail=1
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

run cafe_to_ending res://ui/ending/end_card.tscn 'flag("ended")' \
  res://night/snow_area/snow_area.tscn 900 --state="$PWD/tests/smoke/cafe_stove_ready.json" \
  --open=res://puzzles/cafe/cafe.tscn --talk --click=1232,320@80 --click=486,652@100 --click=647,420@115
run ended_save res://ui/ending/end_card.tscn 'flag("ended")' \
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
  case $lang in
    ja) next="次へ" bell="中へ入ると、扉の上のベルが鳴る。" ;;
    zh_Hant) next="繼續" bell="你一踏進門，門上的鈴鐺就響了。" ;;
  esac
  run_text "cafe_in_$lang" "$next" "$bell" "${cafe[@]}" --lang=$lang
done

day=res://day/locations/arcade.tscn
kissa=-1.6,-0.6 window=4.1,-0.6 counter=6,-0.6
run prologue_to_morning res://day/apartment/apartment.tscn \
  '.Day == 1 and .Slot == "Afternoon" and .Money == 3000 and .Goal == "Find a winter coat"' \
  $night 1900 --state="$PWD/tests/smoke/prologue.json" --talk --hold=move_right@440-1400
run first_shift $day \
  '.Slot == "Evening" and .Money == 8000 and flag("first_shift") and .Goal == "Buy the coat before the shop closes"' \
  $day 1800 --state="$PWD/tests/smoke/day1_afternoon.json" --use=$kissa@20 --talk
sold='.Day == 1 and .Slot == "Evening" and .Money == 200 and item("down_coat") and .Goal == ""'
run coat_sale $day "$sold" \
  $day 500 --state="$PWD/tests/smoke/day1_paid.json" --use=$counter@20 --talk
run counter_first $day "$sold"' and .Flags == ["kenta_met", "coat_price_heard", "first_shift"]' \
  $day 3000 --state="$PWD/tests/smoke/day1_afternoon.json" --at=$window@5 --use=$counter@100 --use=$kissa@200 --use=$counter@300 --talk
run job_first $day "$sold"' and .Flags == ["first_shift", "kenta_met", "coat_price_heard"]' \
  $day 3000 --state="$PWD/tests/smoke/day1_afternoon.json" --use=$kissa@20 --at=$window@100 --use=$counter@200 --talk
run_text kenta_waits_for_the_box "In the Winter Gear window, a red down coat hangs on a dummy, as if summer never happened." "Next" \
  $day 90 --state="$PWD/tests/smoke/day1_afternoon.json" --yarn=Mission_NotNow@1 --at=$window --tap=interact@40
run evening_to_night_one $night '.Day == 1 and .Slot == "Night" and item("down_coat")' \
  res://day/apartment/apartment.tscn 400 --state="$PWD/tests/smoke/day1_evening.json" --at=-3.6,-0.6 --tap=interact@20 --talk

taps=(); for f in $(seq 20 20 600); do taps+=(--tap=interact@$f); done
PLAYED=Night_One run night_one_ignores_extra_e $night '.Day == 1 and .Slot == "Night"' \
  $night 700 --state="$PWD/tests/smoke/night_one.json" "${taps[@]}"
taps=(); for f in $(seq 440 20 640); do taps+=(--tap=interact@$f); done
PLAYED=Prologue run prologue_ignores_extra_e $night '.Day == 0 and .Slot == "Night"' \
  $night 700 --state="$PWD/tests/smoke/prologue.json" --talk=420 "${taps[@]}"

rm -rf "$out"
exit $fail
