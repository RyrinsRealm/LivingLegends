# Remakes the proof's lantern models from the upright box lantern (origin at its base, y up, 0.321 m tall):
#   python -I lanterns.py <upright lantern .glb> <models folder>
# Writes proof-lantern.glb (for the hand), proof-lantern-ground.glb (standing on the ground), proof-lantern-hip.glb
# (the proof-lantern-hip prop, kept for test worlds holding one) and proof-lantern-hip-part.glb (the body part in core's
# hip place). proof-lantern-ground.glb is the upright lantern unchanged, so it serves as the source too.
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


def ground(p):
    # As it stands, origin at its base, so it stands on the ground: the hand model, dropped, lay half in it.
    return p


def hip(p):
    # Upright, hanging from the top of its handle, as core hung it at the hip up to 1.3.0-test.3.
    x, y, z = p
    return (x, y - TOP, z)


def hip_part(p):
    # A rigid part drawn from the pelvis joint: y up, the wearer facing +z and their right at -x. The lantern hangs at
    # the right of the belt, a little forward, its handle's top about level with the joint. At 0.22 out it sat half
    # inside the leg; 0.30 puts its inner edge where its middle was.
    x, y, z = p
    return (x - 0.30, y - TOP / 2 - 0.15, z + 0.05)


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
make(source, folder / "proof-lantern.glb", "proof-lantern", hand, hand_normal)
make(source, folder / "proof-lantern-ground.glb", "proof-lantern-ground", ground, lambda n: n)
make(source, folder / "proof-lantern-hip.glb", "proof-lantern-hip", hip, lambda n: n)
make(source, folder / "proof-lantern-hip-part.glb", "proof-lantern-hip-part", hip_part, lambda n: n)
