# Remakes the proof's lantern models from the upright box lantern (origin at its base, y up, 0.321 m tall):
#   python -I lanterns.py <upright lantern .glb> <models folder>
# Writes proof-lantern.glb (for the hand and the ground), proof-lantern-belt.glb (a rigid part on the pelvis) and
# proof-lantern-hip.glb (the prop core hangs at the hip).
import json
import struct
import sys
from pathlib import Path

TOP = 0.321


def hand(p):
    # Origin at the grip, the top of the handle, and the lantern below it along +z: a held model's up is its -z, as
    # Lampenfach's notes found when an upright lantern stuck out sideways from the hand.
    x, y, z = p
    return (x, z, TOP - y)


def hand_normal(n):
    x, y, z = n
    return (x, z, -y)


def belt(p):
    # The pelvis joint is the origin, in the character's axes: y up, the wearer faces +z, their left is +x. It hangs
    # upright from the left of the belt, a little forward of the joint.
    x, y, z = p
    return (x + 0.26, y - TOP - 0.05, z + 0.04)


def hip(p):
    # Upright, hanging from the top of its handle: core turns a hip prop's +y to the wearer's up.
    x, y, z = p
    return (x, y - TOP, z)


def read(path):
    data = Path(path).read_bytes()
    size = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + size])
    at = 20 + size
    blob = bytearray(data[at + 8:at + 8 + struct.unpack_from("<I", data, at)[0]])
    return gltf, blob


def write(path, gltf, blob):
    text = json.dumps(gltf, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    blob = bytes(blob) + b"\0" * (-len(blob) % 4)
    total = 12 + 8 + len(text) + 8 + len(blob)
    out = struct.pack("<III", 0x46546C67, 2, total)
    out += struct.pack("<I4s", len(text), b"JSON") + text
    out += struct.pack("<I4s", len(blob), b"BIN\0") + blob
    Path(path).write_bytes(out)


def remap(gltf, blob, attribute, move):
    accessor = gltf["accessors"][gltf["meshes"][0]["primitives"][0]["attributes"][attribute]]
    view = gltf["bufferViews"][accessor["bufferView"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    moved = []
    for i in range(accessor["count"]):
        p = move(struct.unpack_from("<3f", blob, start + 12 * i))
        struct.pack_into("<3f", blob, start + 12 * i, *p)
        moved.append(p)
    if "min" in accessor:
        accessor["min"] = [round(min(p[k] for p in moved), 4) for k in range(3)]
        accessor["max"] = [round(max(p[k] for p in moved), 4) for k in range(3)]


def make(source, target, name, move, move_normal):
    gltf, blob = read(source)
    remap(gltf, blob, "POSITION", move)
    remap(gltf, blob, "NORMAL", move_normal)
    gltf["nodes"][0]["name"] = gltf["meshes"][0]["name"] = name
    write(target, gltf, blob)


source, folder = sys.argv[1], Path(sys.argv[2])
make(source, folder / "proof-lantern-belt.glb", "proof-lantern-belt", belt, lambda n: n)
make(source, folder / "proof-lantern.glb", "proof-lantern", hand, hand_normal)
make(source, folder / "proof-lantern-hip.glb", "proof-lantern-hip", hip, lambda n: n)
