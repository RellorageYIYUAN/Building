"""Read-only B handoff check. Run with Python 3.10+ from any directory.

Targets this project's Unity text prefabs and the two local FBX 7400 exporters.
Checks mesh and placement data on disk, not runtime physics, reach or frame rate.
"""
import csv
import json
import math
import re
import struct
import sys
import zlib
from collections import Counter
from itertools import combinations
from pathlib import Path


ROOT = Path(__file__).resolve().parents[4]
ART = ROOT / "Deliverables/Art"
KIT = ART / "Palace_B"
ASSETS = ROOT / "Assets/Workshop"
PREFABS = ASSETS / "Prefabs/Art"
ANCHORS = {
    "Workbench": ("AssemblyAnchor", (0, 800, 0)),
    "Stand": ("DisplayAnchor", (0, 760, 0)),
    "Lantern": ("HangAnchor", (0, 690, 0)),
    "Sign": ("SignAnchor", (0, 1149, -72)),
}
ZERO = (0, 0, 0)
EPS = 0.01  # Millimetres. Exclude coplanar support surfaces from interference tests.


def require(condition, message):
    if not condition:
        raise ValueError(message)


def near(actual, expected, label, tolerance=EPS):
    require(math.dist(actual, expected) <= tolerance, f"{label}: {actual} != {expected}")


def text(file):
    return file.read_text(encoding="utf-8-sig")


def field(source, key):
    match = re.search(rf"(?m)^[ \t]*{key}: (.+)$", source)
    require(match, f"Missing field {key}")
    return match[1]


def vector(source, key):
    return tuple(float(n) for n in re.findall(r"[xyzw]: ([^,}]+)", field(source, key)))


def guid(path):
    value = field(text(path.with_name(path.name + ".meta")), "guid")
    require(re.fullmatch("[0-9a-f]{32}", value), f"{path}: invalid GUID")
    return value


def documents(prefab, types):
    """Return fileID -> text for the allowed Unity document types only."""
    blocks = re.split(r"(?m)^--- !u!(\d+) &(-?\d+)(?: stripped)?\n", text(prefab))[1:]
    result = {}
    for kind, identifier, body in zip(*[iter(blocks)] * 3):
        require(int(kind) in types, f"{prefab.name}: unexpected component !u!{kind}")
        require(identifier not in result, f"{prefab.name}: duplicate fileID")
        result[identifier] = body
    return result


def ref(source, key):
    match = re.search(r"fileID: (-?\d+)", field(source, key))
    require(match, f"Invalid {key} reference")
    return match[1]


def nodes(docs, root):
    # Only non-stripped objects have a GameObject entry in the local prefab.
    result = {}
    for obj_id, obj in docs.items():
        if not obj.startswith("GameObject:"):
            continue
        name = field(obj, "m_Name")
        require(name not in result and field(obj, "m_IsActive") == "1", f"{root}: {name}")
        ids = re.findall(r"component: \{fileID: (-?\d+)\}", obj)
        types = [docs[i].split(":", 1)[0] for i in ids]
        wanted = ["Transform", "MeshFilter", "MeshRenderer"] if name == "Visual" else ["Transform"]
        require(types == wanted, f"{root}/{name}: unexpected components {types}")
        require(all(ref(docs[i], "m_GameObject") == obj_id for i in ids), f"{root}/{name}: owner")
        tr = docs[ids[0]]
        near(vector(tr, "m_LocalScale"), (1, 1, 1), name + " scale", 1e-6)
        near(vector(tr, "m_LocalRotation"), (0, 0, 0, 1), name + " rotation", 1e-6)
        result[name] = (ids[0], tuple(v * 1000 for v in vector(tr, "m_LocalPosition")))
    root_id, position = result[root]
    near(position, ZERO, root)
    require(ref(docs[root_id], "m_Father") == "0", root + " root")
    children = [i for i, _ in result.values() if i != root_id]
    require(all(ref(docs[i], "m_Father") == root_id for i in children), root + " parent links")
    require(sorted(child_ids(docs[root_id])) == sorted(children), root + " child links")
    return result


def child_ids(tr):
    return re.findall(r"^  - \{fileID: (-?\d+)\}", tr, re.M)


def check_model(name, resolution):
    prefab = PREFABS / (name + ".prefab")
    docs = documents(prefab, {1, 4, 23, 33})
    objects = nodes(docs, name)
    expected = {"Visual": ZERO}
    if name in ANCHORS:
        anchor, pos = ANCHORS[name]
        expected[anchor] = pos
    require(set(objects) == {name, *expected}, name + " hierarchy")
    require(len(docs) == 2 * len(objects) + 2, name + " orphan component")
    for node, pos in expected.items():
        near(objects[node][1], pos, node)
    folder = ASSETS / "Art/Parametric" / name
    fbx = folder / (name + ".fbx")
    mat = folder / (name + ".mat")
    serialized = text(prefab)
    require(ref(serialized, "m_Mesh") != "0" and "guid: " + guid(fbx) in field(serialized, "m_Mesh"),
            name + " mesh link")
    require("m_Materials:\n  - {fileID: 2100000, guid: " + guid(mat) in serialized, name + " material")
    require(field(serialized, "m_Enabled") == "1", name + " renderer disabled")
    importer = text(fbx.with_suffix(".fbx.meta"))
    for key, value in {"globalScale": "1", "isReadable": "0", "addColliders": "0"}.items():
        require(field(importer, key) == value, f"{name}.fbx {key}")
    source = text(mat)
    require("933532a4fcc9baf4fa0491de14d08ed7" in field(source, "m_Shader"), name + " URP Lit")
    for suffix, slots in [("BaseColor", ["BaseMap"]), ("Mask", ["MetallicGlossMap", "OcclusionMap"])]:
        image = folder / f"{name}_{suffix}.png"
        meta = text(image.with_suffix(".png.meta"))
        for slot in slots:
            require(f"- _{slot}:\n        m_Texture: {{fileID: 2800000, guid: {guid(image)}" in source,
                    f"{name} wrong _{slot}")
        require(field(meta, "sRGBTexture") == str(int(suffix == "BaseColor")), image.name + " sRGB")
        require(field(meta, "isReadable") == "0" and field(meta, "enableMipMap") == "1",
                image.name + " CPU copy/mipmaps")
        require(png_size(image) == (resolution, resolution), image.name + " dimensions")
    return objects[name][0]


def png_size(image):
    with image.open("rb") as f:
        header = f.read(24)
    require(header[:8] == b"\x89PNG\r\n\x1a\n" and header[12:16] == b"IHDR", image.name)
    return struct.unpack_from(">II", header, 16)


def check_layout(roots):
    docs = documents(PREFABS / "PalaceReference.prefab", {1, 4, 1001})
    palace = nodes(docs, "PalaceReference")
    group_id, position = palace["AssemblyRoot"]
    near(position, ZERO, "AssemblyRoot")
    require(len(palace) == 2 and len(docs) == 22, "Expected two nodes and nine nested prefab pairs")
    instances = {}
    for tr_id in child_ids(docs[group_id]):
        tr = docs[tr_id]
        instance = docs[ref(tr, "m_PrefabInstance")]
        require(ref(instance, "m_TransformParent") == group_id, "AssemblyRoot parent link")
        overrides = dict(re.findall(r"propertyPath: (.+)\n      value: (.+)", instance))
        part = overrides["m_Name"]
        model = part.split("_")[0]
        source = guid(PREFABS / (model + ".prefab"))
        require(part not in instances and source in field(instance, "m_SourcePrefab"), part + " source")
        require(source in field(tr, "m_CorrespondingSourceObject") and
                ref(tr, "m_CorrespondingSourceObject") == roots[model], part + " root reference")
        allowed = {"m_Name", "m_LocalPosition", "m_LocalRotation", "m_LocalEulerAnglesHint"}
        require(all(key.split(".")[0] in allowed for key in overrides), part + " unexpected override")
        for key in ("m_RemovedComponents", "m_RemovedGameObjects", "m_AddedGameObjects", "m_AddedComponents"):
            require(field(instance, key) == "[]", part + " structural override")
        rot = tuple(float(overrides["m_LocalRotation." + a]) for a in "xyzw")
        near(rot, (0, 0, 0, 1), part + " rotation", 1e-6)
        instances[part] = tuple(1000 * float(overrides["m_LocalPosition." + a]) for a in "xyz")

    tray_docs = documents(PREFABS / "TrayRoot.prefab", {1, 4})
    require(len(tray_docs) == 20, "Expected ten empty transforms and their GameObjects")
    tray = nodes(tray_docs, "TrayRoot")
    homes = {k: pos for k, (_, pos) in tray.items() if k != "TrayRoot"}
    rows = list(csv.DictReader(text(KIT / "placement.csv").splitlines()))
    require(len(rows) == len(instances) == 9 and set(instances) == set(homes) == {r["id"] for r in rows},
            "Nine unique instance and tray IDs required")
    for row in rows:
        part = row["id"]
        for key, target in [("assembly", instances), ("tray", homes)]:
            near(target[part], tuple(float(row[f"{key}_{a}_m"]) * 1000 for a in "xyz"), part + " " + key)
    return instances, homes


def check_preview(triangles):
    scene = text(ASSETS / "Scenes/PalaceArtPreview.unity")
    by_guid = {guid(PREFABS / (name + ".prefab")): name for name in triangles}
    require(len(by_guid) == len(triangles), "Duplicate prefab GUID")
    names = Counter(by_guid[g] for g in re.findall(r"m_SourcePrefab: .+guid: (\w+),", scene))
    require(set(names) == set(triangles) and names["Rack"] == names["PalaceReference"] == 2,
            "PalaceArtPreview missing kit links")
    total = sum(n * triangles[name] for name, n in names.items())
    print(f"PalaceArtPreview: {total} instanced triangles before culling (not a runtime measurement).")


def check_sprites():
    # Predict the RGBA32 allocation only. The existing JS check covers pixels and borders.
    sprites = json.loads(text(ART / "UI_B/sprites.json"))
    require(len(sprites) == len({s["name"] for s in sprites}) == 18, "Expected 18 UI sprites")
    total = 0
    for sprite in sprites:
        image = ASSETS / "Art/UI" / (sprite["name"] + ".png")
        meta = text(image.with_suffix(".png.meta"))
        w, h = png_size(image)
        require((w, h) == (sprite["width"], sprite["height"]), image.name + " size")
        require(field(meta, "isReadable") == "0" and field(meta, "textureType") == "8", image.name)
        total += w * h
        if field(meta, "enableMipMap") == "1":
            while w > 1 or h > 1:
                w, h = max(1, w // 2), max(1, h // 2)
                total += w * h
    print(f"18 UI sprites: {4 * total / 2**20:.2f} MiB if all resident as RGBA32 with configured mipmaps.")


def fbx_mesh(name, info):
    """Read the arrays emitted by Palace_B and Parametric_B, not a general FBX reader."""
    data = (ASSETS / "Art/Parametric" / name / (name + ".fbx")).read_bytes()
    require(data.startswith(b"Kaydara FBX Binary  \x00\x1a\x00" + struct.pack("<I", 7400)), name + " FBX version")

    def array(key, kind):
        marker = bytes([len(key)]) + key + kind
        start = data.index(marker) + len(marker)
        count, encoding, length = struct.unpack_from("<III", data, start)
        require(encoding == 1, f"{name}: unsupported FBX array {key}")
        raw = zlib.decompress(data[start + 12:start + 12 + length])
        return struct.unpack(f"<{count}{kind.decode()}", raw)

    # Exporters reflect X and convert millimetres to centimetres.
    xyz = array(b"Vertices", b"d")
    points = [(-x * 10, y * 10, z * 10) for x, y, z in zip(*[iter(xyz)] * 3)]
    indices = array(b"PolygonVertexIndex", b"i")
    uv = array(b"UV", b"d")
    require(len(indices) == 3 * info["triangles"] and len(uv) == len(indices) * 2, name + " triangle/UV count")
    require(all(-1e-6 <= n <= 1.000001 for n in uv), name + " UV range")
    faces = []
    for a, b, c in zip(*[iter(indices)] * 3):
        require(min(a, b, ~c) >= 0, name + " non-triangular face")
        faces.append((points[a], points[b], points[~c]))
    w, h, d = info["size_mm"]
    near(tuple(map(min, zip(*points))), (-w / 2, 0, -d / 2), name + " min")
    near(tuple(map(max, zip(*points))), (w / 2, h, d / 2), name + " max")
    return faces


def clip(poly, axis, edge, direction):
    # Half-plane clipping includes edges crossing an item's footprint without a vertex inside.
    result = []
    for a, b in zip(poly, poly[1:] + poly[:1]):
        inside = (a[axis] - edge) * direction >= 0
        if inside:
            result.append(a)
        if inside != ((b[axis] - edge) * direction >= 0):
            t = (edge - a[axis]) / (b[axis] - a[axis])
            result.append(tuple(x + t * (y - x) for x, y in zip(a, b)))
    return result


def rack_clearance(rack, name, home, size, piece):
    x, y, z = home
    x -= -1600 if x < 0 else 1600
    w, _, depth = size
    require(min(abs(y - 710), abs(y - 925)) < EPS, name + " shelf height")
    support = contact(rack, y, ZERO)
    foot = contact(piece, 0, (x, y, z))
    require(foot and all(covers(p, support) for tri in foot for p in tri), name + " off shelf")
    front, back = -math.inf, math.inf
    for face in rack:
        poly = clip(face, 1, y + EPS, 1)
        poly = clip(clip(poly, 0, x - w / 2, 1), 0, x + w / 2, -1)
        if not poly:
            continue
        zs = [p[2] for p in poly]
        if max(zs) < z:
            front = max(front, max(zs))
        else:
            back = min(back, min(zs))
    gaps = (z - depth / 2 - front, back - z - depth / 2)
    require(all(math.isfinite(v) and v > 0 for v in gaps), f"{name} rack lift blocked: {gaps}")
    if name == "Roof_01":
        require(min(gaps) >= 11 - EPS, "Roof below front shelf design clearance")
        print("Roof vertical lift envelope, rack front/back clearance: %.3f / %.3f mm" % gaps)


def contact(mesh, height, offset):
    return [tuple((x + offset[0], z + offset[2]) for x, _, z in tri)
            for tri in mesh if all(abs(v[1] - height) < EPS for v in tri)]


def covers(point, triangles):
    """True when a non-degenerate projected triangle covers this X/Z sample."""
    x, z = point
    for tri in triangles:
        cross = [(q[0] - p[0]) * (z - p[1]) - (q[1] - p[1]) * (x - p[0])
                 for p, q in zip(tri, tri[1:] + tri[:1])]
        if abs(sum(cross)) > 1e-8 and (min(cross) >= -1e-6 or max(cross) <= 1e-6):
            return True
    return False


def pillar_seats(mesh, assembly):
    for name in ("Frame", "Bracket"):
        projected = (tuple((x, z) for x, _, z in face) for face in mesh[name])
        require(not covers((0, 0), projected), name + " central opening obstructed")
    for name, height in [("Base", 44), ("Frame", 0)]:
        origin = assembly[name + "_01"]
        surface = contact(mesh[name], height, origin)
        for i in range(1, 5):
            point = assembly[f"Pillar_{i:02d}"]
            seam = point[1] + (132 if name == "Frame" else 0)
            require(abs(origin[1] + height - seam) < EPS and covers(point[::2], surface),
                    f"{name} pillar {i} unsupported at centre")


def ridge_joint(mesh, assembly):
    roof = assembly["Roof_01"]
    ridge = assembly["Ridge_01"]
    require(abs(roof[1] + 106 - ridge[1]) < EPS, "Roof to ridge height")
    seat = contact(mesh["Roof"], 106, roof)
    area = sum(abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2 for a, b, c in seat)
    require(abs(area - 284 * 24) < 0.1, "Roof seat area")
    foot = contact(mesh["Ridge"], 0, ridge)
    margins = []
    for axis, width, limit in [(0, 284, 280), (1, 24, 22)]:
        top = [p[axis] for t in seat for p in t]
        bottom = [p[axis] for t in foot for p in t]
        require(abs(max(top) - min(top) - width) < EPS and max(bottom) - min(bottom) <= limit + EPS, "Joint width")
        margins.append(min(min(bottom) - min(top), max(top) - max(bottom)))
    require(min(margins) > 0, "Ridge contact footprint exceeds roof seat")
    print("Ridge seat minimum X/Z clearance: %.3f / %.3f mm" % tuple(margins))


def check_spacing(layout, info, tray):
    boxes = {}
    for key, (x, y, z) in layout.items():
        w, h, d = info[key.split("_")[0]]["size_mm"]
        boxes[key] = [(x - w/2, x + w/2), (y, y + h), (z - d/2, z + d/2)]
    for a, b in combinations(boxes, 2):
        # For the tray also check separation throughout a straight vertical lift.
        overlap = [min(v, q) - max(u, p) for (u, v), (p, q) in zip(boxes[a], boxes[b])]
        require(min(overlap[::2] if tray else overlap) <= EPS, f"{a}, {b}: overlapping envelopes")
    if not tray:
        dimensions = tuple(max(v for _, v in axis) - min(u for u, _ in axis) for axis in zip(*boxes.values()))
        near(dimensions, (600, 400, 420), "Palace dimensions")


def main():
    info = {d["name"]: d for d in json.loads(text(KIT / "checks.json"))}
    require(len(info) == 13, "Expected 13 entries in Palace_B/checks.json")
    roots = {name: check_model(name, item["map_size"]) for name, item in info.items()}
    assembly, homes = check_layout(roots)
    mesh = {name: fbx_mesh(name, item) for name, item in info.items()}
    tris = sum(len(mesh[key.split("_")[0]]) for key in assembly)
    print(f"13 FBX + 26 maps + 15 prefabs + 4 anchors. Assembly and tray: 9 each, {tris} assembled triangles.")
    check_preview({k: len(v) for k, v in mesh.items()} | {"PalaceReference": tris, "TrayRoot": 0})
    check_sprites()
    check_spacing(assembly, info, False)
    check_spacing(homes, info, True)
    pillar_seats(mesh, assembly)
    for key, home in homes.items():
        name = key.split("_")[0]
        rack_clearance(mesh["Rack"], key, home, info[name]["size_mm"], mesh[name])
    ridge_joint(mesh, assembly)
    print("PASS: static B art checks. Run UI_B/source/check.cjs --require-meta for sprite checks.")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, IndexError, OSError, struct.error, zlib.error) as exc:
        sys.exit(f"FAIL: {exc}")
