"""Check Songfeng's live addresses, launcher archive and optional Android payloads. Read-only."""
import argparse
import hashlib
import json
import re
import struct
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
UI = ROOT / "Assets/_UIAssets/UI"
LOGOS = ROOT / "Assets/Art/Logo"
ARCHIVE = ROOT / "BrandKit/Archive/BeforeSongfeng.zip"
STREAM = ROOT / "Assets/StreamingAssets"


def check(ok, detail):
    if not ok:
        raise ValueError(str(detail))


def read(path):
    return json.loads(path.read_bytes())


def md5(data):
    return hashlib.md5(data).hexdigest()


def sha(data):
    return hashlib.sha256(data).hexdigest()


def icon_report():
    icons = sorted(LOGOS.glob("app_icon_*.png"))
    check(icons, "No icons")
    player = (ROOT / "ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8-sig")
    targets = player[player.index("  m_BuildTargetIcons:"):player.index("  m_BuildTargetBatching:")]
    guids = re.compile(r"guid: ([a-f0-9]{32})")
    mapped = guids.findall(targets)
    with zipfile.ZipFile(ARCHIVE) as old:
        entries = json.loads(old.read("SHA256.json").decode("utf-8-sig"))
        for path, digest in entries.items():
            check(sha(old.read(path)) == digest, path)
        check(guids.findall(old.read("ProjectSettings/IconMapping.txt").decode()) == mapped, "Launcher mapping changed")
        found = []
        for icon in icons:
            key = icon.relative_to(ROOT).as_posix()
            data = icon.read_bytes()
            expected = tuple(map(int, re.search(r"_(\d+)x(\d+)(?:_flat)?\.png$", key).groups()))
            check(data[:8] == b"\x89PNG\r\n\x1a\n" and struct.unpack(">II", data[16:24]) == expected, key)
            check(sha(data) != entries[key], "Still using original icon " + key)
            meta = (ROOT / (key + ".meta")).read_bytes()
            previous = old.read(key + ".meta").decode()
            check(guids.findall(previous) == guids.findall(meta.decode()), "GUID changed " + key)
            if "adaptive_fg_" in key:
                section = meta.decode().split("buildTarget: Android", 1)[1].split("spriteSheet:", 1)[0].split("- serializedVersion:", 1)[0]
                for setting in ("overridden: 1", "textureFormat: 4", "textureCompression: 0"):
                    check(setting in section, "Image must use uncompressed RGBA32 " + key)
            found.append(guids.search(meta.decode()).group(1))
        check(len(found) == len(set(found)) and set(mapped) == set(found), "Unmapped icons")
    return dict(mappedSlots=len(mapped), files=len(icons), archiveEntries=len(entries), archiveSha256=sha(ARCHIVE.read_bytes()))


def art_report():
    config = ROOT / "Assets/ConfigJson"
    enemies = {row["resName"] for row in read(config / "tbenemydata.json")}
    towers = {(row["type"], row["level"], row["resName"]) for row in read(config / "tbtowerinfo.json")}
    levels = read(config / "tbsceneinfo.json")
    terms = read(config / "tblocalization.json")
    portraits = UI / "TacticalForge/Portraits"
    required = {portraits / (key + ".png") for key in enemies}
    for kind, grade, name in towers:
        base = name.removeprefix("Tower_")[:-1]
        suffix = "" if grade == 1 else "-lv" + str(grade)
        required.add(UI / "TacticalForge/TowerPortraits" / ("tower-" + base.lower() + suffix + ".png"))
        if grade == 1:
            required.add(UI / "TacticalForge/TowerBuildIcons" / ("tower-" + base.lower() + ".png"))
            required.add(UI / ("UI_TowerIcon_" + base + ".png"))
    for key in enemies | {k for _, _, k in towers}:
        folder = "Enemies" if key in enemies else "Towers"
        required.add(ROOT / "Assets/Art/Battle3D/Models" / folder / ("B3D_" + key + ".fbx"))
        required.add(ROOT / "Assets/Prefabs/Battle3D" / folder / ("B3D_" + key + ".prefab"))
    paintings = set((UI / "Songfeng").glob("*.png"))
    required.update(paintings)
    required.update((ROOT / "Assets/Prefabs/UI").glob("*.prefab"))
    required.update((ROOT / "Assets/HotUpdateUI").glob("*.prefab"))
    required.update(config / (name + ".json") for name in ("tblocalization", "tbenemydata", "tbtowerinfo"))
    previews = set((UI.parent / "LevelPreviews").glob("LevelPreview_*.png"))
    check(len(previews) == len(levels), "Incorrect level preview count")
    required.update(previews)
    for path in required:
        check(path.is_file() and Path(str(path) + ".meta").is_file(), path)
    return dict(enemies=len(enemies), towers=len(towers), levels=len(levels), terms=len(terms),
                paintings=len(paintings), requiredFiles=len(required)), {f.relative_to(ROOT).as_posix() for f in required}


def package_report(apk, required):
    release = read(STREAM / "boot-release.json")
    version = release["resourceVersion"]
    source = ROOT / "Bundles/Android/FreeTower" / version
    catalog = STREAM / "yoo/FreeTower"
    manifest = "FreeTower_" + version
    report = read(source / (manifest + ".report"))
    paths = {row["AssetPath"] for row in report["AssetInfos"]}
    check(not (required - paths), sorted(required - paths))
    logos = {p for p in paths if p.startswith("Assets/Art/Logo/app_icon_")}
    check(logos == {"Assets/Art/Logo/app_icon_512x512.png"}, logos)
    key = "Assets/_UIAssets/UI/TacticalForge/Portraits/Enemy_"
    check({k for k in paths if k.startswith(key)} == {k for k in required if k.startswith(key)}, "Portrait list mismatch")
    check(md5((catalog / (manifest + ".bytes")).read_bytes()) == release["manifestMd5"], "Manifest hash")
    check((catalog / "FreeTower.version").read_text().strip() == version, "Package version")
    bundles = {b["FileName"]: b for b in report["BundleInfos"]}
    builtin = read(catalog / "BuiltinCatalog.json")
    check(builtin["PackageVersion"] == version, "Builtin version")
    check(set(bundles) == {e["FileName"] for e in builtin["Entries"]}, "Bundle list mismatch")
    for filename, bundle in bundles.items():
        check(md5((catalog / filename).read_bytes()) == bundle["FileHash"], filename)
    directory = STREAM / "HybridCLR"
    dlls = {name: digest for digest, name in re.findall(
        r"(?m)^([0-9a-f]{32})  (.+\.dll)$", (directory / "md5.txt").read_text(encoding="utf-8-sig"))}
    check({f.name for f in directory.glob("*.dll")} == set(dlls), "Metadata file set")
    for filename, digest in dlls.items():
        check(md5((directory / filename).read_bytes()) == digest, filename)
    for item in release["dlls"]:
        check(dlls[item["name"]] == item["md5"], item["name"])
    expected = [STREAM / "boot-release.json"] + [f for d in (catalog, directory) for f in d.iterdir()
                                              if f.is_file() and f.suffix != ".meta"]
    with zipfile.ZipFile(apk) as archive:
        assemblies = set(json.loads(archive.read("assets/bin/Data/ScriptingAssemblies.json"))["names"])
        check("FTProject.AOT.dll" in assemblies, "No AOT")
        check(all(item["name"] in assemblies for item in release["dlls"]), "Missing hot assembly")
        managers = archive.read("assets/bin/Data/globalgamemanagers").lower()
        check(b"bootui/hotupdateview" in managers, "Boot panel not registered in Resources")
        for path in expected:
            check(archive.read("assets/" + path.relative_to(STREAM).as_posix()) == path.read_bytes(), path)
        for abi in ("arm64-v8a", "armeabi-v7a"):
            check(archive.getinfo("lib/" + abi + "/libil2cpp.so").file_size > 0, abi)
        check(archive.testzip() is None, "Corrupt APK")
    return dict(apk=apk.name, bytes=apk.stat().st_size, sha256=sha(apk.read_bytes()), releaseId=release["id"],
                addressableAssets=len(paths), bundles=len(bundles), filesCompared=len(expected),
                dlls=len(dlls), hudBundleBytes=next(b["FileSize"] for b in bundles.values()
                                                  if b["BundleName"] == "freetower_ui_hud.bundle"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apk", type=Path, help="Also verify local Android package and build report")
    args = parser.parse_args()
    art, required = art_report()
    result = {"art": art, "launcher": icon_report()}
    if args.apk:
        result["android"] = package_report(args.apk, required)
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
