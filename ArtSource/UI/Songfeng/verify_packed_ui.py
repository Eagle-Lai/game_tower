"""Inspect the UI serialized in our Android APK without loading mobile assets in a desktop editor.

Optional dependency for this check only: UnityPy 1.25.2. Does not start a player or write to Assets.
"""
import argparse
import collections
import json
import zipfile
from pathlib import Path

import UnityPy

from verify_sync import ROOT, STREAM, check, md5, read


def payload(archive, name):
    key = "assets/bin/Data/" + name
    if key in archive.namelist():
        return archive.read(key)
    count = sum(path.startswith(key + ".split") for path in archive.namelist())
    check(count > 0, name)
    return b"".join(archive.read(key + ".split" + str(index)) for index in range(count))


def boot(archive):
    env = UnityPy.Environment()
    for name in ("level0", "sharedassets0.assets", "globalgamemanagers", "globalgamemanagers.assets"):
        env.load_file(payload(archive, name), name=name)
    managers = env.cabs["globalgamemanagers"]
    resources = next(obj.read_typetree()["m_Container"] for obj in managers.objects.values()
                     if obj.type.name == "ResourceManager")
    ptr = dict(resources)["bootui/hotupdateview"]
    source = managers.externals[ptr["m_FileID"] - 1].path
    prefab = env.load_file(payload(archive, source), name=source)
    check(prefab.objects[ptr["m_PathID"]].read_typetree()["m_Name"] == "HotUpdateView", "Boot Resources")
    assets = {obj.read_typetree()["m_Name"] for obj in env.cabs["sharedassets0.assets"].objects.values()
              if obj.type.name in ("Sprite", "Font")}
    check({"loading", "NotoSansCJKsc-Regular", "app_icon_512x512"} <= assets, assets)
    texts = []
    for scene in (prefab, env.cabs["level0"]):
        names = set()
        scripts = collections.Counter()
        for obj in scene.objects.values():
            if obj.type.name == "GameObject":
                names.add(obj.read_typetree()["m_Name"])
            if obj.type.name == "MonoBehaviour":
                # Stripped player data only exposes the native header for custom components.
                script = obj.read_typetree(check_read=False)["m_Script"]
                host = scene.externals[script["m_FileID"] - 1].path.lower()
                scripts[env.cabs[host].objects[script["m_PathID"]].read_typetree()["m_ClassName"]] += 1
        check({"HotUpdateView", "Bg", "ProgressBar", "PauseBtn", "RetryBtn"} <= names, names)
        check(scripts["HotUpdateView"] == 1 and scripts["TextMeshProUGUI"] > 0, scripts)
        texts.append(scripts["TextMeshProUGUI"])
    check(texts[0] == texts[1], "Inconsistent Boot prefab and scene")
    return dict(resources="BootUI/HotUpdateView", scene="level0", labels=texts[0], artwork=sorted(assets))


def pointers(value):
    if isinstance(value, dict):
        if "m_PathID" in value and "m_FileID" in value:
            if value["m_PathID"]:
                yield value
        else:
            for item in value.values():
                yield from pointers(item)
    elif isinstance(value, (list, tuple)):
        for item in value:
            yield from pointers(item)


def ui(archive):
    version = read(STREAM / "boot-release.json")["resourceVersion"]
    root = ROOT / "Bundles/Android/FreeTower" / version
    catalog = read(root / ("FreeTower_" + version + ".report"))
    bundles = {row["BundleName"]: row for row in catalog["BundleInfos"]}
    env = UnityPy.Environment()
    pending = ["freetower_boot_ui.bundle", "freetower_ui_hud.bundle"]
    visited = set()
    while pending:
        key = pending.pop()
        if key in visited:
            continue
        visited.add(key)
        info = bundles[key]
        data = archive.read("assets/yoo/FreeTower/" + info["FileName"])
        check(md5(data) == info["FileHash"], key)
        env.load_file(data, name=info["FileName"])
        pending.extend(info["DependBundles"])
    env.load_file(payload(archive, "unity default resources"), name="unity default resources")
    objects = {(o.assets_file.name.lower(), o.path_id): (o.type.name, o.read_typetree())
               for o in env.objects if o.assets_file.name.lower().startswith("cab-")}

    def resolve(src, ptr):
        name = src
        if ptr["m_FileID"]:
            name = env.cabs[src].externals[ptr["m_FileID"] - 1].path.split("/")[-1].lower()
        return name, ptr["m_PathID"]

    def target(src, ptr, expected):
        actual, fields = objects[resolve(src, ptr)]
        check(actual == expected, (actual, expected, ptr))
        return fields

    enemies = {row["resName"] for row in read(ROOT / "Assets/ConfigJson/tbenemydata.json")}
    towers = ["tower-" + kind + suffix for suffix in ("", "-lv2", "-lv3") for kind in ("normal", "power", "retard")]
    expected = {file.relative_to(ROOT).as_posix() for folder in ("Assets/Prefabs/UI", "Assets/HotUpdateUI")
                for file in (ROOT / folder).glob("*.prefab")}
    prefabs = set()
    refs = streams = 0
    scripts = collections.Counter()
    counts = {}
    fonts = set()
    for (src, identity), (kind, data) in objects.items():
        for ptr in pointers(data):
            file, number = resolve(src, ptr)
            check(file in env.cabs and number in env.cabs[file].objects, (src, identity, file, number))
            refs += 1
        if kind == "Texture2D":
            stream = data["m_StreamData"]
            if stream["size"]:
                reader = env.cabs[stream["path"].split("/")[-1].lower()]
                check(0 <= stream["offset"] <= reader.Length - stream["size"], data["m_Name"])
                streams += 1
        if kind == "AssetBundle":
            for path, info in data["m_Container"]:
                if path.endswith(".prefab"):
                    check(target(src, info["asset"], "GameObject")["m_Name"] == Path(path).stem, path)
                    prefabs.add(path)
        if kind != "MonoBehaviour":
            continue
        script = target(src, data["m_Script"], "MonoScript")["m_ClassName"]
        scripts[script] += 1
        if script == "TextMeshProUGUI":
            font = target(src, data["m_fontAsset"], "MonoBehaviour")
            fonts.add(font["m_Name"])
        if script in ("LevelDetailView", "MonsterCodexView"):
            entries = data["enemyPortraits" if script == "LevelDetailView" else "portraits"]
            check(len(entries) == len(enemies) and {p["resource"] for p in entries} == enemies, script)
            for entry in entries:
                check(target(src, entry["sprite"], "Sprite")["m_Name"] == entry["resource"], entry)
            counts[script] = len(entries)
        if script in ("TowerInfoView", "TowerCodexItem", "SellConfirmView"):
            names = [target(src, ptr, "Sprite")["m_Name"] for ptr in data["portraits"]]
            check(names == towers, (script, names))
            counts[script] = len(names)
    check(prefabs == expected, prefabs ^ expected)
    check(len(counts) == 5 and fonts == {"TacticalSans"}, (counts, fonts))
    return dict(bundles=sorted(visited), prefabs=len(prefabs), objects=len(objects), references=refs,
                textureStreams=streams, behaviours=sum(scripts.values()), labels=scripts["TextMeshProUGUI"],
                fonts=sorted(fonts), portraits=counts)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    args = parser.parse_args()
    with zipfile.ZipFile(args.apk) as archive:
        print(json.dumps(dict(boot=boot(archive), ui=ui(archive)), ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
