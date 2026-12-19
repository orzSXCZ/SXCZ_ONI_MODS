"""Check animation metadata in the local game without exporting any game assets."""

import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / ".tools" / "unity-art-reader"))
import UnityPy

CLIPS = {
    "anim_idles_default": ["idle_default"],
    "anim_loco_new": ["fall_loop"],
    "floor_rocket": ["ui"],
    "walls": ["off"],
    "rocket_hatch_door": ["closed"],
    "storagelocker": ["on"],
    "rocket_interior_port_gas_in": ["gas_in"],
    "rocket_interior_port_gas_out": ["gas_out"],
    "rocket_control_station": ["working_loop", "on_alert"],
    "ceilinglight": ["on"],
    "rocket_self_destruct": ["explode"],
    "escape_pod": ["landing", "grounded_pre", "deploying"],
    "anim_interacts_escape_pod": ["deploying"],
}
for number in range(1, 4):
    CLIPS[f"rocket_debris{number}"] = ["falling", "land", "landed"]


def metadata(data):
    if isinstance(data, str):
        data = data.encode("utf-8", "surrogateescape")
    if data[:4] != b"ANIM":
        raise ValueError("Expected ANIM data")
    count, = struct.unpack_from("<i", data, 16)
    offset = 20
    clips = {}
    for _ in range(count):
        length, = struct.unpack_from("<i", data, offset)
        offset += 4
        name = data[offset:offset + length].decode()
        offset += length
        _, rate, frames = struct.unpack_from("<ifi", data, offset)
        offset += 12
        clips[name] = (frames, rate)
        for _ in range(frames):
            elements, = struct.unpack_from("<i", data, offset + 16)
            offset += 20 + elements * 60
    return clips


def inspect(path, found):
    environment = UnityPy.load(str(path))
    for obj in environment.objects:
        if obj.type.name != "TextAsset":
            continue
        name = obj.peek_name() or ""
        if name.endswith("_anim") and name[:-5] in CLIPS:
            found[name[:-5]] = metadata(obj.read().m_Script)


def check(data):
    found = {}
    for path in (data / "sharedassets0.assets", data / "StreamingAssets" / "expansion1_bundle"):
        inspect(path, found)
    checked = 0
    for file, clips in CLIPS.items():
        for clip in clips:
            frames, rate = found.get(file, {}).get(clip, (0, 0))
            if frames < 1 or rate <= 0:
                raise ValueError(f"Missing or invalid clip {file} {clip}")
            checked += 1
    frames, rate = found["escape_pod"]["deploying"]
    if (frames, rate) != found["anim_interacts_escape_pod"]["deploying"]:
        raise ValueError("Pod and crew exit are out of sync")
    print(f"PASS {checked} KAnim clips in {len(found)} files, pod and passenger exit both {frames} frames")


if __name__ == "__main__":
    check(Path(sys.argv[1]).parent)
