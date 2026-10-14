#!/usr/bin/env bash
set -euo pipefail
# Independently synthesized inputs; no reference-project assets are used.
fixture_dir=${1:?Supply an output fixture directory}
mkdir -p "$fixture_dir"
ffmpeg -hide_banner -loglevel error -y -f lavfi -i 'testsrc2=size=96x64:rate=30000/1001:duration=1.2' -an -c:v ffv1 -threads 1 "$fixture_dir/video.mkv"
ffmpeg -hide_banner -loglevel error -y -f lavfi -i 'testsrc2=size=160x90:rate=60:duration=5' -an -c:v ffv1 -threads 1 "$fixture_dir/long-video.mkv"
ffmpeg -hide_banner -loglevel error -y -f lavfi -i 'sine=frequency=1000:sample_rate=48000:duration=1.2' -ac 2 -c:a pcm_s16le "$fixture_dir/audio.wav"
ffmpeg -hide_banner -loglevel error -y -f lavfi -i 'testsrc2=size=96x64:rate=30:duration=1.2' -f lavfi -i 'sine=frequency=1000:sample_rate=48000:duration=1.2' -ac 2 -c:v ffv1 -threads 1 -c:a pcm_s16le -shortest "$fixture_dir/av.mkv"
printf 'RPF independently authored invalid media fixture\n' > "$fixture_dir/corrupt.bin"
python3 - "$fixture_dir" <<'PY'
import pathlib,sys
directory=pathlib.Path(sys.argv[1]);width,height=64,16
rgba=((255,0,0,255),(0,255,0,128),(0,0,255,0),(17,33,65,77))
(directory/'rgba.raw').write_bytes(b''.join(bytes(rgba[x//16]) for y in range(height) for x in range(width)))
# BT.709 limited-range integer samples for black, white, red and green.
yuv=((16,128,128),(235,128,128),(63,102,240),(173,42,26))
planes=bytes(yuv[x//16][0] for y in range(height) for x in range(width))
planes+=bytes(yuv[x//8][1] for y in range(height//2) for x in range(width//2))
planes+=bytes(yuv[x//8][2] for y in range(height//2) for x in range(width//2))
(directory/'limited709.raw').write_bytes(planes)
PY
ffmpeg -hide_banner -loglevel error -y -f rawvideo -pixel_format rgba -video_size 64x16 -framerate 1 -i "$fixture_dir/rgba.raw" -frames:v 1 -c:v ffv1 -level 3 -pix_fmt bgra -threads 1 "$fixture_dir/rgba.mkv"
ffmpeg -hide_banner -loglevel error -y -f rawvideo -pixel_format yuv420p -video_size 64x16 -framerate 1 -color_range tv -colorspace bt709 -color_trc bt709 -color_primaries bt709 -i "$fixture_dir/limited709.raw" -frames:v 1 -c:v ffv1 -color_range tv -colorspace bt709 -color_trc bt709 -color_primaries bt709 -threads 1 "$fixture_dir/limited709.mkv"
