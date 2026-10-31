#!/bin/bash
# Stops the sample and the nested Weston started by start-under-weston.sh.
# Usage: stop-under-weston.sh <evidence-dir>
OUT="$1"
. "$OUT/pids.env"
echo "SAMPLE_ALIVE_BEFORE_STOP=$(kill -0 $SPID 2>/dev/null && echo yes || echo no)" >> "$OUT/session.log"
kill -TERM $SPID 2>/dev/null
sleep 2
echo "SAMPLE_ALIVE_AFTER_TERM=$(kill -0 $SPID 2>/dev/null && echo yes || echo no)" >> "$OUT/session.log"
kill -TERM $WPID 2>/dev/null
sleep 2
echo "WESTON_ALIVE_AFTER_TERM=$(kill -0 $WPID 2>/dev/null && echo yes || echo no)" >> "$OUT/session.log"
rm -rf "$RT"
echo "STOP $(date -u +%FT%TZ)" >> "$OUT/session.log"
echo "STOPPED"
