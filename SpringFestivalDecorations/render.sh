#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
python3 tests/verify.py
node tests/art.cjs
node tools/build/show.cjs | ffmpeg -nostdin -hide_banner -loglevel error -y -f rawvideo -pix_fmt rgba -s 1600x900 -r 24 -i pipe:0 -an -c:v libx264 -threads 4 -preset veryfast -crf 17 -pix_fmt yuv420p -movflags +faststart ChineseNewYear-Preview.mp4
ffmpeg -nostdin -v error -xerror -i ChineseNewYear-Preview.mp4 -f null -
ffprobe -v error -show_entries stream=codec_name,width,height,nb_frames,duration -of compact ChineseNewYear-Preview.mp4
