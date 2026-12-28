# Remakes the proof's camp models:
#   python -I camp.py <tent .glb> <sleeping bag .glb> <models folder>
# The tent and the sleeping bag are the ones legends-items-proof 0.2.0-test.10 shipped, exported from Living Lethargy's
# camp_kit.blend (git show 7dad341:proof/LegendsItemsProof/models/proof-tent.glb > tent.glb, and the same for
# proof-bedroll.glb). Never feed it its own output: every run stretches again.
# Writes proof-tent.glb (3.2 m wide, 4.2 m long, 2.8 m at the ridge over 1.2 m side walls, its back closed with its own
# fabric), proof-bedroll.glb (1 m by 3 m along x, the way the game's Camp Bed lies: its placement box is 2.8 m along x
# and 1 m along z) and proof-pack.glb: the whole camp as it stands from the pack's spot, since the game draws a prop's
# model as its ghost. That is the tent and bag just written, where the proof's PieceSpecs put them, and a ring of eight
# stones standing in for the fire (the campfire piece has the game's bonfire look, no model of the proof's own):
# 3.2 m wide, z -3.7 (the tent's back) to 3.5, 2.8 m high.
import json
import math
import struct
import sys
import zlib
from pathlib import Path

TENT_LENGTH, TENT_WIDTH, RIDGE, WALL = 4.2, 3.2, 2.8, 1.2
BAG_LENGTH, BAG_WIDTH = 3.0, 1.0
FLOAT, USHORT = 5126, 5123


def read(path):
    data = Path(path).read_bytes()
    size = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + size])
    at = 20 + size
    blob = bytearray(data[at + 8:at + 8 + struct.unpack_from("<I", data, at)[0]])
    return gltf, blob


def write(path, gltf, blob):
    gltf["buffers"] = [{"byteLength": len(blob)}]
    text = json.dumps(gltf, separators=(",", ":")).encode()
    text += b" " * (-len(text) % 4)
    blob = bytes(blob) + b"\0" * (-len(blob) % 4)
    total = 12 + 8 + len(text) + 8 + len(blob)
    out = struct.pack("<III", 0x46546C67, 2, total)
    out += struct.pack("<I4s", len(text), b"JSON") + text
    out += struct.pack("<I4s", len(blob), b"BIN\0") + blob
    Path(path).write_bytes(out)


def vectors(gltf, blob, index):
    accessor = gltf["accessors"][index]
    width = {"VEC2": 2, "VEC3": 3}[accessor["type"]]
    view = gltf["bufferViews"][accessor["bufferView"]]
    start = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
    stride = view.get("byteStride", 4 * width)
    return [struct.unpack_from("<%df" % width, blob, start + stride * i) for i in range(accessor["count"])], start, stride


def remap(gltf, blob, index, move):
    points, start, stride = vectors(gltf, blob, index)
    moved = [move(p) for p in points]
    for i, p in enumerate(moved):
        struct.pack_into("<3f", blob, start + stride * i, *p)
    accessor = gltf["accessors"][index]
    if "min" in accessor:
        accessor["min"] = [min(p[k] for p in moved) for k in range(3)]
        accessor["max"] = [max(p[k] for p in moved) for k in range(3)]
    return moved


def unit(v):
    length = math.sqrt(sum(c * c for c in v)) or 1.0
    return tuple(c / length for c in v)


def turn(q, v):
    x, y, z, w = q
    tx, ty, tz = 2 * (y * v[2] - z * v[1]), 2 * (z * v[0] - x * v[2]), 2 * (x * v[1] - y * v[0])
    return (v[0] + w * tx + y * tz - z * ty, v[1] + w * ty + z * tx - x * tz, v[2] + w * tz + x * ty - y * tx)


def node_transform(node):
    # Translation, rotation and scale, as glTF applies them (scale first). No node here has a matrix or children.
    scale = node.get("scale", [1, 1, 1])
    q = node.get("rotation", [0, 0, 0, 1])
    move = node.get("translation", [0, 0, 0])

    def point(p):
        p = turn(q, tuple(p[k] * scale[k] for k in range(3)))
        return tuple(p[k] + move[k] for k in range(3))

    def normal(n):
        return unit(turn(q, tuple(n[k] / scale[k] for k in range(3))))

    return point, normal


def append(gltf, blob, data, target, component, kind, count, bounds=None):
    blob += b"\0" * (-len(blob) % 4)
    gltf["bufferViews"].append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data), "target": target})
    blob += data
    accessor = {"bufferView": len(gltf["bufferViews"]) - 1, "componentType": component, "count": count, "type": kind}
    if bounds:
        accessor["min"], accessor["max"] = bounds
    gltf["accessors"].append(accessor)
    return len(gltf["accessors"]) - 1


def add_mesh(gltf, blob, name, material, points, normals, uvs, triangles):
    floats = lambda rows: b"".join(struct.pack("<%df" % len(r), *r) for r in rows)
    bounds = ([min(p[k] for p in points) for k in range(3)], [max(p[k] for p in points) for k in range(3)])
    attributes = {
        "POSITION": append(gltf, blob, floats(points), 34962, FLOAT, "VEC3", len(points), bounds),
        "NORMAL": append(gltf, blob, floats(normals), 34962, FLOAT, "VEC3", len(normals)),
        "TEXCOORD_0": append(gltf, blob, floats(uvs), 34962, FLOAT, "VEC2", len(uvs)),
    }
    flat = [i for t in triangles for i in t]
    indices = append(gltf, blob, struct.pack("<%dH" % len(flat), *flat), 34963, USHORT, "SCALAR", len(flat))
    gltf["meshes"].append({"name": name, "primitives": [{"attributes": attributes, "indices": indices, "material": material}]})
    gltf["nodes"].append({"name": name, "mesh": len(gltf["meshes"]) - 1})
    gltf["scenes"][gltf.get("scene", 0)]["nodes"].append(len(gltf["nodes"]) - 1)


def tent(source, target):
    gltf, blob = read(source)
    # Each part's node turns it up from Blender's z; baked in here so the stretch below runs along the ridge (z).
    for node in gltf["nodes"]:
        point, normal = node_transform(node)
        primitive = gltf["meshes"][node["mesh"]]["primitives"][0]
        remap(gltf, blob, primitive["attributes"]["POSITION"], point)
        remap(gltf, blob, primitive["attributes"]["NORMAL"], normal)
        for key in ("translation", "rotation", "scale"):
            node.pop(key, None)

    fabric_mesh = next(i for i, m in enumerate(gltf["meshes"]) if m["name"].startswith("Tent"))
    fabric = gltf["meshes"][fabric_mesh]["primitives"][0]
    points, _, _ = vectors(gltf, blob, fabric["attributes"]["POSITION"])
    low, high = min(p[2] for p in points), max(p[2] for p in points)
    stretch = TENT_LENGTH / (high - low)
    middle = (low + high) / 2
    centre = (min(p[0] for p in points) + max(p[0] for p in points)) / 2
    half = (max(p[0] for p in points) - min(p[0] for p in points)) / 2
    top = max(p[1] for p in points)
    raise_fabric = walls(half, top)
    # The poles splay out past the fabric at the ground, so they stand inside it as a frame at each end, the same
    # shape made smaller.
    sticks = gltf["meshes"][next(i for i, m in enumerate(gltf["meshes"]) if m["name"].startswith("Sticks"))]["primitives"][0]
    stick_points, _, _ = vectors(gltf, blob, sticks["attributes"]["POSITION"])
    pole_wide = (TENT_WIDTH / 2) / max(abs(p[0] - centre) for p in stick_points)
    pole_high = RIDGE / max(p[1] for p in stick_points)
    for mesh in gltf["meshes"]:
        primitive = mesh["primitives"][0]
        if primitive is sticks:
            shape = lambda p: ((p[0] - centre) * pole_wide, p[1] * pole_high)
        else:
            shape = lambda p: raise_fabric(p[0] - centre, p[1])
        before, _, _ = vectors(gltf, blob, primitive["attributes"]["POSITION"])
        normals, start, step = vectors(gltf, blob, primitive["attributes"]["NORMAL"])
        for i, (p, n) in enumerate(zip(before, normals)):
            struct.pack_into("<3f", blob, start + step * i, *bent(shape, p, n, stretch))
        remap(gltf, blob, primitive["attributes"]["POSITION"], lambda p: (*shape(p), (p[2] - middle) * stretch))

    # The back panel follows the fabric's A-frame: the highest fabric at each 0.1 m across, a little inside it.
    points, _, _ = vectors(gltf, blob, fabric["attributes"]["POSITION"])
    left, right = min(p[0] for p in points), max(p[0] for p in points)
    steps = round((right - left) / 0.1)
    xs = [left + (right - left) * i / steps for i in range(steps + 1)]
    heights = []
    for x in xs:
        near = [p[1] for p in points if abs(p[0] - x) <= 0.06]
        heights.append(max(near) * 0.97 if near else 0.0)
    back = -TENT_LENGTH / 2 + 0.02
    # One texel of the fabric, from a vertex halfway up the roof, so the panel is the tent's own cloth and no seam.
    uvs, _, _ = vectors(gltf, blob, fabric["attributes"]["TEXCOORD_0"])
    roof = min(range(len(points)), key=lambda i: abs(points[i][0] - 0.75) + abs(points[i][1] - 1.2) + abs(points[i][2]))
    cloth = uvs[roof]
    panel = [(x, 0.0, back) for x in xs] + [(x, h, back) for x, h in zip(xs, heights)]
    triangles = []
    for i in range(steps):
        a, b, c, d = i, i + 1, steps + 1 + i, steps + 2 + i
        triangles += [(a, b, d), (a, d, c)]
    add_mesh(gltf, blob, "Tent_Back", fabric["material"], panel, [(0.0, 0.0, 1.0)] * len(panel), [cloth] * len(panel), triangles)
    write(target, gltf, blob)


def bent(shape, p, n, stretch):
    # A normal goes through the inverse transpose of the shape's slope at the point. Where the shape pins points to an
    # edge it has no slope, and the old normal is kept.
    e = 1e-4
    (x0, y0), (x1, y1), (x2, y2) = shape(p), shape((p[0] + e, p[1], p[2])), shape((p[0], p[1] + e, p[2]))
    a, b, c, d = (x1 - x0) / e, (x2 - x0) / e, (y1 - y0) / e, (y2 - y0) / e
    det = a * d - b * c
    if abs(det) < 1e-6:
        return unit((n[0], n[1], n[2] / stretch))
    return unit(((d * n[0] - c * n[1]) / det, (-b * n[0] + a * n[1]) / det, n[2] / stretch))


def walls(half, top):
    """The A-frame tent's fabric (half its width at the ground, top at the ridge) raised into 1.2 m side walls under a
    roof up to the new ridge. Heights map in two straight pieces split where the walls end along the fabric, and each
    height is widened to the new shape there, so the ridge and the hem keep their places in the fabric."""
    new_half = TENT_WIDTH / 2
    roof = math.hypot(new_half, RIDGE - WALL)
    split = top * WALL / (WALL + roof)
    climb = (RIDGE - WALL) / (top - split)

    def raise_point(x, y):
        old = half * (1 - y / top)
        if y <= split:
            height = y * WALL / split
            wide = new_half / old
        else:
            height = WALL + (y - split) * climb
            # The roof's slope over the fabric's: the same at every height, so also past the ridge.
            wide = (climb * top) / half * new_half / (RIDGE - WALL)
        x = x * wide
        # Ropes and hems a little outside the fabric stay on it, so nothing stands out past the walls.
        edge = 1.01 * (new_half if height <= WALL else new_half * (RIDGE - height) / (RIDGE - WALL))
        return (max(-edge, min(edge, x)) if edge > 0 else 0.0, min(height, RIDGE))

    return raise_point


def bag(source, target):
    gltf, blob = read(source)
    primitive = gltf["meshes"][0]["primitives"][0]
    points, _, _ = vectors(gltf, blob, primitive["attributes"]["POSITION"])
    long = BAG_LENGTH / (max(p[2] for p in points) - min(p[2] for p in points))
    wide = BAG_WIDTH / (max(p[0] for p in points) - min(p[0] for p in points))
    # A quarter turn about +y, so its length (z) runs along x and its head end (-z) is at -x.
    remap(gltf, blob, primitive["attributes"]["POSITION"], lambda p: (p[2] * long, p[1], -p[0] * wide))
    remap(gltf, blob, primitive["attributes"]["NORMAL"], lambda n: unit((n[2] / long, n[1], -n[0] / wide)))
    write(target, gltf, blob)


def png(width, height, rgba):
    rows = b"".join(b"\0" + bytes(rgba[y * width * 4:(y + 1) * width * 4]) for y in range(height))
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(rows, 9)) + chunk(b"IEND", b""))


STONE, STONE_DARK = (128, 124, 116), (96, 92, 86)
# Where the proof's PieceSpecs put the tent and the bag, from the pack's spot; the fire's middle.
TENT_AT, BAG_AT, BAG_FACING, FIRE_Z = (0.0, 0.0, -1.6), (-0.8, 0.0, -2.1), 270, 3.0


def stone_texture():
    # 16 by 16 grey with darker flecks, so the ring reads as stone.
    size = 16
    pixels = bytearray()
    for y in range(size):
        for x in range(size):
            pixels += bytes(STONE_DARK if (x * 7 + y * 3) % 5 == 0 else STONE) + b"\xff"
    return png(size, size, pixels)


def copy_view(gltf, blob, data):
    blob += b"\0" * (-len(blob) % 4)
    gltf["bufferViews"].append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data)})
    blob += data
    return len(gltf["bufferViews"]) - 1


def retextured(value, offset):
    # A material with every texture index moved past the textures already there.
    if isinstance(value, dict):
        return {k: (v + offset if k == "index" else retextured(v, offset)) for k, v in value.items()}
    return value


def place(gltf, blob, source, point, normal):
    """Every mesh of the .glb at source added to gltf, with its materials, textures and images, its points moved by
    point and its normals by normal. Baked into the vertices: its nodes carry no transform (tent and bag write none)."""
    part, data = read(source)
    first_image, first_texture, first_material = len(gltf["images"]), len(gltf["textures"]), len(gltf["materials"])
    first_sampler = len(gltf["samplers"])
    for image in part.get("images", []):
        view = part["bufferViews"][image["bufferView"]]
        at = view.get("byteOffset", 0)
        gltf["images"].append({**image, "bufferView": copy_view(gltf, blob, data[at:at + view["byteLength"]])})
    gltf["samplers"] += part.get("samplers", [])
    for texture in part.get("textures", []):
        moved = {**texture, "source": texture["source"] + first_image}
        if "sampler" in texture:
            moved["sampler"] = texture["sampler"] + first_sampler
        gltf["textures"].append(moved)
    gltf["materials"] += [retextured(m, first_texture) for m in part.get("materials", [])]
    floats = lambda rows: b"".join(struct.pack("<%df" % len(r), *r) for r in rows)
    for node in part["nodes"]:
        mesh = part["meshes"][node["mesh"]]
        primitives = []
        for primitive in mesh["primitives"]:
            attributes = {}
            for name, index in primitive["attributes"].items():
                rows, _, _ = vectors(part, data, index)
                bounds = None
                if name == "POSITION":
                    rows = [point(p) for p in rows]
                    bounds = ([min(r[k] for r in rows) for k in range(3)], [max(r[k] for r in rows) for k in range(3)])
                elif name == "NORMAL":
                    rows = [normal(n) for n in rows]
                attributes[name] = append(gltf, blob, floats(rows), 34962, FLOAT, "VEC%d" % len(rows[0]), len(rows), bounds)
            accessor = part["accessors"][primitive["indices"]]
            view = part["bufferViews"][accessor["bufferView"]]
            at = view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
            size = {USHORT: 2, 5125: 4}[accessor["componentType"]]
            indices = append(gltf, blob, bytes(data[at:at + size * accessor["count"]]), 34963, accessor["componentType"], "SCALAR", accessor["count"])
            primitives.append({"attributes": attributes, "indices": indices, "material": primitive["material"] + first_material})
        gltf["meshes"].append({"name": mesh["name"], "primitives": primitives})
        gltf["nodes"].append({"name": node["name"], "mesh": len(gltf["meshes"]) - 1})
        gltf["scenes"][0]["nodes"].append(len(gltf["nodes"]) - 1)


def moved_by(offset, degrees=0):
    # Turned about +y the way core turns a piece (x' = x cos + z sin, z' = -x sin + z cos), then moved.
    sin, cos = math.sin(math.radians(degrees)), math.cos(math.radians(degrees))
    turn_y = lambda v: (v[0] * cos + v[2] * sin, v[1], -v[0] * sin + v[2] * cos)
    return (lambda p: tuple(a + b for a, b in zip(turn_y(p), offset))), (lambda n: unit(turn_y(n)))


def stones(points, normals, uvs, triangles):
    # Eight rough blocks round the fire's middle, each 0.16 m along the ring, 0.16 m out and 0.12 m high, so the ring is
    # 1 m across. Each block's top is a little smaller than its foot.
    ring, along, out, high = 0.42, 0.08, 0.08, 0.12
    for i in range(8):
        a = 2 * math.pi * i / 8
        centre = (ring * math.sin(a), FIRE_Z + ring * math.cos(a))
        across, radial = (math.cos(a), -math.sin(a)), (math.sin(a), math.cos(a))
        corners = []
        for y, shrink in ((0.0, 1.0), (high, 0.7)):
            for s_along, s_out in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                x = centre[0] + (s_along * along * across[0] + s_out * out * radial[0]) * shrink
                z = centre[1] + (s_along * along * across[1] + s_out * out * radial[1]) * shrink
                corners.append((x, y, z))
        for face in ((4, 5, 6, 7), (0, 3, 2, 1), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            quad = [corners[k] for k in face]
            u = [quad[1][k] - quad[0][k] for k in range(3)]
            v = [quad[3][k] - quad[0][k] for k in range(3)]
            n = unit((u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]))
            first = len(points)
            points += quad
            normals += [n] * 4
            uvs += [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
            triangles += [(first, first + 2, first + 1), (first, first + 3, first + 2)]


def pack(target, tent_model, bag_model):
    image = stone_texture()
    gltf = {
        "asset": {"version": "2.0", "generator": "legends-items-proof camp.py"},
        "scene": 0,
        "scenes": [{"nodes": []}],
        "nodes": [],
        "meshes": [],
        "materials": [{"name": "proof-pack-stone", "pbrMetallicRoughness": {"baseColorTexture": {"index": 0}, "metallicFactor": 0.0, "roughnessFactor": 0.95}}],
        "textures": [{"sampler": 0, "source": 0}],
        "samplers": [{"magFilter": 9729, "minFilter": 9987}],
        "images": [{"name": "proof-pack-stone", "mimeType": "image/png", "bufferView": 0}],
        "bufferViews": [{"buffer": 0, "byteOffset": 0, "byteLength": len(image)}],
        "accessors": [],
    }
    blob = bytearray(image)
    place(gltf, blob, tent_model, *moved_by(TENT_AT))
    place(gltf, blob, bag_model, *moved_by(BAG_AT, BAG_FACING))
    points, normals, uvs, triangles = [], [], [], []
    stones(points, normals, uvs, triangles)
    add_mesh(gltf, blob, "proof-pack-fire-ring", 0, points, normals, uvs, triangles)
    write(target, gltf, blob)


tent_source, bag_source, folder = sys.argv[1], sys.argv[2], Path(sys.argv[3])
tent(tent_source, folder / "proof-tent.glb")
bag(bag_source, folder / "proof-bedroll.glb")
pack(folder / "proof-pack.glb", folder / "proof-tent.glb", folder / "proof-bedroll.glb")
