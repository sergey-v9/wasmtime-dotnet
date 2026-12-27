#!/bin/sh
# usage: steps.sh <command...>  Runs every step in its own process, so that a crash can't hide the others.
bad=0
for step in library main pool thread threads parallel nested; do
  timeout 60 "$@" $step > /tmp/step.txt 2>&1; code=$?; head -20 /tmp/step.txt
  [ $code = 0 ] && grep -q "$step: ok" /tmp/step.txt || { echo "  $step: FAILED, exit $code"; bad=1; }
done
exit $bad
