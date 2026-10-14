#!/usr/bin/env bash
set -euo pipefail
fixture_dir=${1:?Supply an output fixture directory}
mkdir -p "$fixture_dir"
for geometry in 1280x720 1920x1080 3840x2160; do
  ffmpeg -hide_banner -loglevel error -y -f lavfi -i "testsrc2=size=$geometry:rate=30:duration=3" -an -c:v ffv1 -threads 1 "$fixture_dir/$geometry.mkv"
  # x264 is used solely by fixture generation. It is not a playback dependency
  # or a claim about the distributed FFmpeg licensing/configuration.
  ffmpeg -hide_banner -loglevel error -y -f lavfi -i "testsrc2=size=$geometry:rate=30:duration=3" -an -c:v libx264 -preset fast -crf 20 -threads 4 -pix_fmt yuv420p -movflags +faststart "$fixture_dir/$geometry.mp4"
done
