#!/bin/sh
# usage: steps.sh <command...>  Runs every step in its own process, so that a crash can't hide the others.
bad=0
for step in library main pool thread threads parallel nested; do
  timeout 60 "$@" $step 2>&1 | head -20 > /tmp/step.txt; cat /tmp/step.txt
  grep -q "$step: ok" /tmp/step.txt || { echo "  $step: FAILED"; bad=1; }
done
exit $bad
