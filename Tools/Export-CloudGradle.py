#!/usr/bin/env python3
"""Refresh the portable Gradle snapshot from a successful local Unity Android build."""
import argparse
import hashlib
import json
import os
import re
from pathlib import Path
import shutil
import zipfile
import urllib.request
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parent.parent
SDK_COMMIT = "8ed808855c1dbc2a071abd709824b593977d6c24"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--export", type=Path, default=ROOT / "Library/Bee/Android/Prj/IL2CPP/Gradle")
    parser.add_argument("--apk", type=Path)
    args = parser.parse_args()
    source = args.export.resolve()
    apk = args.apk or source / "launcher/build/outputs/apk/debug/launcher-debug.apk"
    project_version_text = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8-sig")
    project_version_match = re.search(r"^m_EditorVersion:\s*(\S+)", project_version_text, re.MULTILINE)
    if not project_version_match:
        raise ValueError("ProjectSettings/ProjectVersion.txt has no Unity editor version")
    project_editor_version = project_version_match.group(1)
    build_log = ROOT / "Logs/unity6-android-build.log"
    if not build_log.is_file():
        raise ValueError("Successful Unity build log is required to record the player editor version")
    log_text = build_log.read_text(encoding="utf-8", errors="replace")
    build_version_match = re.search(r"Initialize engine version:\s*(\S+)", log_text)
    if not build_version_match:
        raise ValueError("Unity build log does not identify the editor version")
    unity_build_version = build_version_match.group(1)
    identity = json.loads((ROOT / "Marketing/work-info.json").read_text(encoding="utf-8-sig"))
    icon = (ROOT / "Assets/Resources/Icons/AppIcon.png").read_bytes()
    # Refuse stale exports before changing any snapshot files.
    launcher_gradle = (source / "launcher/build.gradle").read_text(encoding="utf-8-sig")
    if ('versionName "' + identity["version"] + '"') not in launcher_gradle:
        raise ValueError("Unity export version differs from work-info.json; rebuild Unity first")
    # Fail before modifying the snapshot if Unity exported the old VR policy.
    android = "{http://schemas.android.com/apk/res/android}"
    application = ET.parse(source / "unityLibrary/src/main/AndroidManifest.xml").getroot().find("application")
    if application is None:
        raise ValueError("Unity library manifest has no application")
    for flag in ("enable_mr_safeguard", "enable_vst"):
        metadata = [node for node in application.findall("meta-data") if node.get(android + "name") == flag]
        if len(metadata) != 1 or metadata[0].get(android + "value") != "1":
            raise ValueError("Unity export requires " + flag + "=1; rebuild with MR Safeguard and passthrough enabled")
    output = ROOT / "AndroidCloud"
    sdk = ROOT / "Packages/com.bytedance.pico.xr"
    dependencies = []
    headers = {"User-Agent": "RealmWardens-build-export"}
    token = os.environ.get("GH_TOKEN") or os.environ.get("GITHUB_TOKEN")
    if token:
        headers["Authorization"] = "Bearer " + token
    request = urllib.request.Request(
        "https://api.github.com/repos/Pico-Developer/PICO-Unity-SDK/git/trees/" + SDK_COMMIT + "?recursive=1",
        headers=headers)
    with urllib.request.urlopen(request, timeout=30) as response:
        tree = {item["path"]: item for item in json.load(response)["tree"]}

    def external_dependency(file, relative_destination):
        matches = [p for p in sdk.rglob(file.name) if p.is_file() and p.read_bytes() == file.read_bytes()]
        if len(matches) != 1:
            raise ValueError("Cannot identify official SDK binary: " + str(file))
        dependency = {
            "path": relative_destination,
            "url": "https://raw.githubusercontent.com/Pico-Developer/PICO-Unity-SDK/" + SDK_COMMIT + "/XR/" + matches[0].relative_to(sdk).as_posix(),
            "sha256": hashlib.sha256(file.read_bytes()).hexdigest(),
        }
        if file.name == "PxrPlatform.aar":
            dependency["sha256"] = "e70059608bd44b414f26a15f4746308ec6cdf42243c0e04b86643eca94aab7d9"
            dependency["note"] = "Official PICO 6.1.1 archive replaces differing local development copy; headset smoke test required."
        blob = tree["XR/" + matches[0].relative_to(sdk).as_posix()]
        dependency["gitBlobSha"] = blob["sha"]
        dependency["apiUrl"] = "https://api.github.com/repos/Pico-Developer/PICO-Unity-SDK/git/blobs/" + blob["sha"]
        dependencies.append(dependency)

    for file in (source / "unityLibrary/libs").iterdir():
        if file.is_file() and file.name != "unity-classes.jar":
            external_dependency(file, "unityLibrary/libs/" + file.name)
    for file in (source / "unityLibrary/src/main/jniLibs/arm64-v8a").glob("libPico*.so"):
        external_dependency(file, "unityLibrary/src/main/jniLibs/arm64-v8a/" + file.name)
    with zipfile.ZipFile(apk) as archive:
        if archive.read("res/drawable-nodpi-v4/spatial_survivor_icon.png") != icon:
            raise ValueError("APK does not use the current icon; rebuild Unity first")
        # The snapshot is a replacement: removed Unity bundles must not survive
        # from an older player and inflate or contaminate the next cloud build.
        asset_root = (output / "unityLibrary/src/main/assets").resolve()
        if not asset_root.is_relative_to(output.resolve()):
            raise ValueError("Snapshot assets escaped the AndroidCloud directory")
        asset_files = {name[len("assets/"):] for name in archive.namelist()
                       if name.startswith("assets/") and not name.endswith("/")}
        if asset_root.is_dir():
            for existing in asset_root.rglob("*"):
                if existing.is_file() and existing.relative_to(asset_root).as_posix() not in asset_files:
                    existing.unlink()
        for module in ("launcher", "unityLibrary"):
            for directory in ("java", "res", "resources"):
                origin = source / module / "src/main" / directory
                if origin.exists():
                    shutil.copytree(origin, output / module / "src/main" / directory, dirs_exist_ok=True)
            destination = output / module / "src/main/AndroidManifest.xml"
            destination.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(source / module / "src/main/AndroidManifest.xml", destination)
        # APK assets and ELF binaries are the exact tested player, without host paths or C++ build caches.
        for name in archive.namelist():
            relative = None
            if name.startswith("assets/") and not name.endswith("/"):
                relative = "unityLibrary/src/main/" + name
            elif name.startswith("lib/arm64-v8a/") and Path(name).name in (
                "libil2cpp.so", "libunity.so", "libmain.so", "lib_burst_generated.so",
                "libc++_shared.so", "libswappywrapper.so",
            ):
                relative = "unityLibrary/src/main/jniLibs/arm64-v8a/" + Path(name).name
            if relative:
                path = output / relative
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_bytes(archive.read(name))
    boot = output / "unityLibrary/src/main/assets/bin/Data/boot.config"
    content = boot.read_text(encoding="utf-8")
    boot.write_text("\n".join(line for line in content.splitlines() if not line.startswith("player-connection-ip=")) + "\n", encoding="utf-8")
    libraries = output / "unityLibrary/libs"
    libraries.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source / "unityLibrary/libs/unity-classes.jar", libraries / "unity-classes.jar")
    shutil.copyfile(source / "unityLibrary/proguard-unity.txt", output / "unityLibrary/proguard-unity.txt")
    # Keep the root Gradle entry point's release identity in sync with Unity.
    gradle_path = output / "launcher/build.gradle"
    gradle = gradle_path.read_text(encoding="utf-8-sig")
    gradle = re.sub(r"\bversionCode\s+\d+", "versionCode " + str(identity["versionCode"]), gradle)
    gradle = re.sub(r"\bversionName\s+['\"][^'\"]+['\"]", "versionName '" + identity["version"] + "'", gradle)
    gradle_path.write_text(gradle, encoding="utf-8", newline="\n")
    git = __import__("subprocess")
    source_commit = git.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    apk_sha256 = hashlib.sha256(apk.read_bytes()).hexdigest()
    previous_snapshot_path = output / "snapshot.json"
    if previous_snapshot_path.is_file():
        previous_snapshot = json.loads(previous_snapshot_path.read_text(encoding="utf-8-sig"))
        if previous_snapshot.get("apkSha256", "").lower() == apk_sha256 and previous_snapshot.get("sourceCommit"):
            source_commit = previous_snapshot["sourceCommit"]
    # The snapshot itself and this exporter are generated-delivery files, so
    # they should not make a clean Unity source tree appear dirty.
    source_status = git.check_output(
        ["git", "status", "--porcelain", "--untracked-files=normal", "--", ".",
         ":!AndroidCloud", ":!Tools/Export-CloudGradle.py"],
        cwd=ROOT, text=True)
    snapshot = {
        "version": identity["version"], "versionCode": identity["versionCode"],
        "packageName": identity["packageName"],
        "sourceCommit": source_commit,
        "sourceWorkingTreeDirty": bool(source_status.strip()),
        "unity": unity_build_version, "projectEditorVersion": project_editor_version,
        "configuration": "Development player, Android release packaging",
        "apkSha256": apk_sha256,
        "runtimeLibraryChange": "Official PICO 6.1.1 PxrPlatform AAR replaces local development archive; headset verification pending.",
        "iconSha256": hashlib.sha256(icon).hexdigest(),
        "sdkCommit": SDK_COMMIT, "dependencies": dependencies,
    }
    (output / "snapshot.json").write_text(json.dumps(snapshot, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("Portable Android snapshot refreshed:", output)
    print("SDK dependencies restored from publisher at Gradle startup:", len(dependencies))


if __name__ == "__main__":
    main()
