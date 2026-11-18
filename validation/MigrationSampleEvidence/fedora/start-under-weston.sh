#!/bin/bash
# Starts a nested Weston compositor inside WSLg and the built RPF migration sample on it.
# Usage: start-under-weston.sh <repo-dir> <evidence-dir>
# The sample must already be built: dotnet build validation/RPF.MigrationSample -c Release
# The Weston socket lives in an ext4 runtime directory because Unix sockets do not work on /mnt/c.
REPO="$1"
OUT="$2"
source /etc/profile.d/rpf-test-env.sh 2>/dev/null
export PATH=/opt/rpf/dotnet:$PATH
export DOTNET_ROOT=/opt/rpf/dotnet
mkdir -p "$OUT"
RT="/home/rpf/rpf-w9-logs/runtime-$$"
rm -rf "$RT"; mkdir -p "$RT"; chmod 700 "$RT"
echo "START $(date -u +%FT%TZ) repo=$(git -C "$REPO" rev-parse HEAD)" > "$OUT/session.log"
# Nested compositor: WAYLAND_DISPLAY is the absolute WSLg socket, so the private socket can live in $RT.
env XDG_RUNTIME_DIR="$RT" WAYLAND_DISPLAY=/mnt/wslg/runtime-dir/wayland-0 \
  setsid weston --backend=wayland --width=1024 --height=640 --socket=rpf-w9-nested \
  --renderer=pixman --idle-time=0 --log="$OUT/weston.log" --no-config > "$OUT/weston.stdout" 2>&1 &
WPID=$!
for i in $(seq 1 60); do [ -S "$RT/rpf-w9-nested" ] && break; sleep 0.5; done
echo "WESTON_SOCKET=$( [ -S "$RT/rpf-w9-nested" ] && echo yes || echo no ) WESTON_PID=$WPID" >> "$OUT/session.log"
# The sample runs as a native Wayland client of the nested compositor. DISPLAY is removed.
env -u DISPLAY XDG_RUNTIME_DIR="$RT" WAYLAND_DISPLAY=rpf-w9-nested \
  setsid dotnet "$REPO/validation/RPF.MigrationSample/bin/Release/net10.0/RPF.MigrationSample.dll" \
  > "$OUT/sample.stdout.log" 2> "$OUT/sample.stderr.log" < /dev/null &
SPID=$!
echo "SAMPLE_PID=$SPID" >> "$OUT/session.log"
printf 'WPID=%s\nSPID=%s\nRT=%s\n' "$WPID" "$SPID" "$RT" > "$OUT/pids.env"
sleep 8
echo "SAMPLE_ALIVE_AFTER_8S=$(kill -0 $SPID 2>/dev/null && echo yes || echo no) $(date -u +%FT%TZ)" >> "$OUT/session.log"
echo "STARTED"
