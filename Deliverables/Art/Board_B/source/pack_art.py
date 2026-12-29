"""Assemble the B art sources and their course attribution sheet. Python 3.10+."""
import argparse
import csv
from hashlib import sha256
import io
import json
from pathlib import Path
import re
import tempfile
import zipfile


ART = Path(__file__).resolve().parents[2]
ROOT = ART.parents[1]
BASE = ART.relative_to(ROOT).as_posix()
TABLE = ART / "sources.csv"
PACKAGE = ART / "OriginalArt_B.zip"
SOURCE = "Assets/Workshop/Art"
PREFABS = "Assets/Workshop/Prefabs/Art"
STATUS = "交付"
SCOPE = "紫禁营造师课程项目及组内联调"
UNKNOWN = "B（真实署名待确认）"
FIELDS = ("编号", "资产", "交付状态", "制作责任人或平台", "设计依据与来源", "制作工具",
          "AI参与范围", "外部任务编号", "制作与修改", "源文件", "成品或记录", "可用范围")

# These experiments have their own identifiers. They never supplied production meshes.
TRIALS = [
    ("Roof_01", "重檐顶试模", "01a2b80f-5f28-767d-97e2-ea8f23fc3644", "05_Roof",
     "四图生成网格、PBR 纹理并重拓扑", "按目标尺寸调整比例，在 URP 中检查檐口与瓦端"),
    ("Bracket_01", "斗栱试模", "01a2b80f-7682-775e-ad2e-bd79b4488927", "04_Bracket",
     "四图生成网格、PBR 纹理并重拓扑", "按目标尺寸调整比例，发现下层开口被遮挡"),
    ("Bracket_High", "斗栱高模", "01a2b81c-282a-723b-bb77-f88d8ba81bac", "04_Bracket",
     "四图生成高模与纹理", "测量上下两层开口，发现中央遮挡"),
    ("Bracket_Low24k", "斗栱重拓扑与去板试验", "01a2b81d-f619-7100-962c-b9de85e4e881",
     "Bracket_High", "以上述高模为输入重拓扑", "本地去除中央悬空板并另存对照件，上层仍遮挡"),
]


def require(condition, message):
    if not condition:
        raise ValueError(message)


def read_csv(name):
    with (ART / name).open(encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))


def canonical(path, data):
    # Git may check out the same source with LF or CRLF, even on the same machine.
    if path.suffix in {".fbx", ".png"}:
        return data
    require(b"\x00" not in data, f"Unexpected binary file: {path}")
    data = data.replace(b"\r\n", b"\n")
    return data.replace(b"\n", b"\r\n") if path.suffix == ".csv" else data


def build_rows(author):
    drawings = {r["编号"]: r for r in read_csv("Tripo_B/sources.csv")}
    bracket, = read_csv("Parametric_B/sources.csv")
    models = read_csv("Palace_B/sources.csv")
    sprites = read_csv("UI_B/sources.csv")
    require(len(models) == 13 and len(sprites) == 18, "Review the asset inventory before packing")
    for item in models:
        key = item["编号"]
        number, name = key.split("_", 1)
        generator = "Parametric_B" if name == "Bracket" else "Palace_B"
        drawing = "palace" if int(number) <= 6 else "court"
        details = item["制作与修改"]
        if key == bracket["编号"]:
            details = bracket["制作修改"] + "。对正面与侧面两层共 12 处开口复检。"
        require(item["Unity预制体"] == f"{PREFABS}/{name}.prefab", key)
        yield (key, item["资产"], STATUS, author, item["原始来源"], item["制作工具"],
               f'OpenAI Codex 辅助{drawings[key]["AI 参与范围"]}，以及模型转换、材质烘焙、Unity 导入和检测代码',
               "无外部建模任务", details,
               f"{BASE}/Tripo_B/source/{drawing}.py、{BASE}/{generator}/source/",
               item["Unity预制体"], item["可用范围"])

    for name, title, desc in [
        ("PalaceReference", "整殿拼合参照", "复用六种模型，四柱为同一预制体的独立实例。对齐九个装配原点"),
        ("TrayRoot", "左右架取件与归位点", "按定位表设置九个空节点，保留相对桌下地面中心的坐标"),
    ]:
        yield (name, title, STATUS, author, "九件装配与托盘点位表", "Python、Unity 6000.7.1f1",
               "OpenAI Codex 辅助布局、坐标计算、预制体生成和检测代码", "无", desc,
               f"{BASE}/Palace_B/placement.csv、{BASE}/Palace_B/source/PalaceArtBuilder.cs",
               f"{PREFABS}/{name}.prefab", SCOPE)

    for item in sprites:
        painted = item["导出文件"].endswith("/PalaceCloud.png")
        sources = "、".join(f"{BASE}/UI_B/{p}" for p in item["源文件"].split(" 与 "))
        yield (item["编号"], item["资产"], "交付 · AI 生成题花" if painted else "交付 · 矢量底图",
               f"OpenAI ImageGen，整理岗位 {author}" if painted else author, item["设计依据"],
               item["制作工具"], item["AI参与范围"], "内置工具未记录编号" if painted else "无",
               item["制作与修改"], sources, item["导出文件"], item["可用范围"])

    yield ("BOARD", "紫禁营造师竖版展板", "单独交付", f"{author}，工坊截图由 A 提供",
           "组内模型、Unity 画面和 docs/增量任务-古建知识工单.md",
           "C++、Node.js、sharp、Python、SVG、Noto Serif SC、Noto Sans SC",
           "OpenAI Codex 辅助分层渲染、标注与版面制作", "无外部建模任务",
           "以六类模型和九件装配坐标制作结构分解图，结合工坊画面排版",
           f"{BASE}/Board_B/source/、{BASE}/Palace_B/Models/、{BASE}/Palace_B/placement.csv、"
           f"{BASE}/Palace_B/Unity/Courtyard.png、docs/Workshop-Finished.png",
           f"{BASE}/Board_B/Board.svg", SCOPE)
    yield ("REF", "小院氛围概念图", "仅配色参考", "OpenAI ImageGen", "项目计划书及组内描述",
           drawings["REF"]["制作工具与来源"], "AI 生成概念图与英文描述", "内置工具未记录编号",
           "参考色彩与材质，未作为模型或贴图", f"{BASE}/Tripo_B/reference/Concept.txt",
           f"{BASE}/Tripo_B/reference/Concept.png", "仅供过程说明")
    for key, title, task, source, ai, desc in TRIALS:
        src = f"{BASE}/Tripo_B/models/{source}/" if source != "Bracket_High" else "试模 Bracket_High"
        yield (f"TEST_{key}", title, "未采用 · 试模", "Meshy 国内版", "组内多视图参考或本组试模",
               "Meshy 7.5、Unity", ai, task, desc, src, "仅登记试验，见本行任务编号", "仅供过程说明")


def source_table(author):
    rows = list(build_rows(author))
    require(len({r[0] for r in rows}) == len(rows), "Duplicate source ID")
    require(all(len(r) == len(FIELDS) and all(r) for r in rows), "Incomplete attribution")
    text = io.StringIO(newline="")
    writer = csv.writer(text)
    writer.writerow(FIELDS)
    writer.writerows(rows)
    return text.getvalue().encode("utf-8-sig"), rows


def read_measure():
    # Both geometry verifiers import this module from a historical work directory.
    # Only this file, never the trial meshes, is needed. A clean clone has it in the source ZIP.
    key = "Meshy_B/Bracket_Retopo/measure.py"
    bundle = ART / "Palace_B/Palace_B_Source.zip"
    if bundle.is_file():
        with zipfile.ZipFile(bundle) as z:
            data = z.read(f"{BASE}/{key}")
    else:
        data = (ART / key).read_bytes()  # Already unpacked in the standalone art ZIP.
    data = canonical(Path(key), data)
    require(sha256(data).hexdigest() == "b3a1a31057a1af23fa6dc17165b6cf63e01b4b72b9c57c9edee50edd1b8f005f",
            "Review changed mesh measurement helper")
    return f"{BASE}/{key}", data


def collect(table, rows):
    """Use an allowlist so local trials, tools and editor state cannot leak into a handoff."""
    measure_path, measure = read_measure()
    items = {f"{BASE}/sources.csv": table, measure_path: measure}

    def add(path):
        path = Path(path)
        require(not path.anchor and ".." not in path.parts, f"Invalid source path: {path}")
        file = ROOT / path
        require(file.is_file() and file.resolve().is_relative_to(ROOT), f"Missing source: {path}")
        items[path.as_posix()] = canonical(path, file.read_bytes())

    def unity(path):
        add(path)
        add(path + ".meta")
        for parent in Path(path).parents:
            if parent.name == "Assets":
                break
            meta = parent.as_posix() + ".meta"
            if meta not in items:
                add(meta)

    for family, names in {
        "Tripo_B": "geometry.py palace.py court.py render.cpp",
        "Parametric_B": "solid.py atlas.py bake.cpp export.py verify.py BracketPreviewBuilder.cs",
        "Palace_B": "kit.py generate.py uv.py bake.cpp bake.py export.py verify.py PalaceArtBuilder.cs",
        "UI_B": "build.cjs check.cjs UISkinCheck.cs PalaceCloud.png PalaceCloud.prompt.txt",
    }.items():
        add(f"{BASE}/{family}/sources.csv")
        for name in names.split():
            add(f"{BASE}/{family}/source/{name}")
    for path in ("Tripo_B/placement.csv", "Palace_B/placement.csv", "Palace_B/checks.json",
                 "UI_B/sprites.json", "Board_B/美术来源说明.md", "Board_B/source/pack_art.py",
                 "Board_B/source/check_art.py"):
        add(f"{BASE}/{path}")
    require(read_csv("Tripo_B/placement.csv") == read_csv("Palace_B/placement.csv"), "Placement mismatch")
    sprite_names = {s["name"] for s in json.loads((ART / "UI_B/sprites.json").read_bytes())}
    for row in rows:
        output = row[10]
        if row[2] == STATUS:
            unity(output)
            if row[0] in ("PalaceReference", "TrayRoot"):
                continue
            name = Path(output).stem
            for suffix in (".fbx", ".mat", "_BaseColor.png", "_Mask.png"):
                unity(f"{SOURCE}/Parametric/{name}/{name}{suffix}")
        if row[0].startswith("UI_"):
            name = Path(output).stem
            require(output == f"{SOURCE}/UI/{name}.png" and name in sprite_names, output)
            sprite_names.remove(name)
            unity(output)
            if name != "PalaceCloud":
                add(f"{BASE}/UI_B/source/vector/{name}.svg")
    require(not sprite_names, "Some UI sprites have no provenance")
    unity(f"{SOURCE}/Parametric/Bracket/StudioFloor.mat")
    for name in ("BracketPreview", "PalaceArtPreview"):
        unity(f"Assets/Workshop/Scenes/{name}.unity")
    return items


def validate(items):
    # Built-in Unity objects plus URP Lit, its version component and URP camera data.
    urp = {b"933532a4fcc9baf4fa0491de14d08ed7", b"d0353a89b1f911e48b9e16bdc9f2e058",
           b"a79441f348de89743a2939f4d699eac1"}
    guids = set()
    for name, data in items.items():
        if name.endswith(".meta"):
            match = re.search(rb"^guid: ([a-f0-9]{32})", data, re.M)
            require(match and match[1] not in guids, f"Invalid or duplicate GUID: {name}")
            guids.add(match[1])
    for name, data in items.items():
        if name.endswith((".prefab", ".unity", ".mat")):
            refs = set(re.findall(rb"guid: ([a-f0-9]{32})", data))
            missing = [g for g in refs - guids - urp if not g.startswith(b"0"*16)]
            require(not missing, f"Unresolved refs: {name}, {missing}")
    for ext, count in ((".fbx", 13), (".prefab", 15), (".svg", 17), (".unity", 2)):
        require(sum(n.endswith(ext) for n in items) == count, f"Unexpected {ext} count")


def verify(archive, items):
    with zipfile.ZipFile(archive) as z:
        require(sorted(z.namelist()) == sorted(items), "ZIP contents differ from source inventory")
        for name, expected in items.items():
            require(z.read(name) == expected, f"Outdated entry: {name}")


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--author", help="Confirmed B credit, defaulting to the last credit in sources.csv")
    cli.add_argument("--check", action="store_true", help="Verify files without writing")
    args = cli.parse_args()
    author = args.author.strip() if args.author is not None else (
        read_csv("sources.csv")[0][FIELDS[3]] if TABLE.exists() else UNKNOWN)
    require(author.strip() and author.strip()[0] not in "=+-@" and not re.search(r"[\r\n\t]", author),
            "Invalid credit")
    table, rows = source_table(author)
    items = collect(table, rows)
    validate(items)
    if args.check:
        require(canonical(TABLE, TABLE.read_bytes()) == table, "Source table has changed")
        verify(PACKAGE, items)
    else:
        with tempfile.TemporaryDirectory(dir=ART) as folder:
            staged = Path(folder) / PACKAGE.name
            with zipfile.ZipFile(staged, "w") as z:
                for name, data in sorted(items.items()):
                    # Fixed metadata avoids recording local usernames and timestamps.
                    z.writestr(zipfile.ZipInfo(name), data, zipfile.ZIP_DEFLATED, compresslevel=6)
            verify(staged, items)
            staged_table = staged.with_name(TABLE.name)
            staged_table.write_bytes(table)
            staged_table.replace(TABLE)
            staged.replace(PACKAGE)
    print(f"OK | {len(rows)} provenance entries | {len(items)} files | {PACKAGE.stat().st_size:,} bytes")


if __name__ == "__main__":
    main()
