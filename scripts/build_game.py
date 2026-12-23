#!/usr/bin/env python3
"""Build the whole game for Linux and, with --smoke, play the season through in the built player.

The build runs in a disposable copy of the project. The finished player is copied to Builds/, which Git
ignores. The smoke gives the player its own configuration folder, so it never touches real saves.
"""
import argparse
import os
from pathlib import Path
import shutil
import subprocess
import sys

try:
    from . import build_poc
    from . import unity_common as unity
except ImportError:
    import build_poc
    import unity_common as unity

NAME = "TheCommonHouse"
OUTPUT = unity.ROOT / "Builds" / "TheCommonHouse-linux"
FONTS = unity.ROOT / "Assets/CommonHouse/Interface/Resources/Fonts"


def read_result(path):
    """The season smoke writes one 'key value' line per fact, and one line for each problem."""
    if not path.is_file():
        raise ValueError("The season smoke wrote no result")
    result = {"problems": []}
    for line in path.read_text(encoding="utf-8").splitlines():
        key, _, value = line.partition(" ")
        if key == "problem":
            result["problems"].append(value)
        else:
            result[key] = value
    if result.get("status") != "passed" or result["problems"]:
        raise ValueError("The season smoke did not pass: " + "; ".join(result["problems"] or [str(result.get("status"))]))
    return result


def smoke(executable, evidence, timeout):
    log = evidence / "player.log"
    command = [str(executable), "-screen-width", "1280", "-screen-height", "720", "-screen-fullscreen", "0",
               "-logFile", str(log), "--common-house-smoke=season"]
    environment = unity.development_env(evidence, "test")
    environment["XDG_CONFIG_HOME"] = str(evidence / "config")
    with (evidence / "player-console.log").open("w") as output:
        code = subprocess.run(command, stdout=output, stderr=subprocess.STDOUT, env=environment, timeout=timeout, check=False).returncode
    result = read_result(evidence / "test-data/smoke/season-result.txt")
    if code:
        raise ValueError(f"The player ended with exit {code}")
    unity.validate_log(log)
    return result


def install(built, output):
    """Replaces an earlier build of ours with this one, with the font licences beside it."""
    if output.exists():
        if not (output / f"{NAME}.x86_64").is_file():
            raise ValueError(f"Refusing to replace a folder that is not an earlier build: {output}")
        shutil.rmtree(output)
    output.parent.mkdir(parents=True, exist_ok=True)
    shutil.copytree(built, output, ignore=shutil.ignore_patterns("*_BackUpThisFolder_ButDontShipItWithYourGame", "*_DoNotShip", "build-editor-receipt.json"))
    licences = output / "licences"
    licences.mkdir()
    for path in sorted(FONTS.glob("*.txt")):
        shutil.copyfile(path, licences / path.name)


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--smoke", action="store_true", help="Play the season in the built player before installing it.")
    parser.add_argument("--editor", help="The pinned Unity Editor executable.")
    parser.add_argument("--output", type=Path, default=OUTPUT)
    parser.add_argument("--timeout", type=int, default=1800, help="Seconds allowed for the build, and again for the smoke.")
    args = parser.parse_args(argv)
    if args.timeout <= 0:
        parser.error("Provide a positive timeout")
    evidence = unity.new_evidence("game-build")
    project = evidence / "project"
    try:
        editor, version = unity.resolve_editor(explicit=args.editor)
        unity.record_source(evidence, unity.snapshot(unity.ROOT, project))
        unity.restore_library(project, version)
        command = [str(editor), "-batchmode", "-nographics", "-quit", "-projectPath", str(project),
                   "-executeMethod", "CommonHouse.Editor.LocalPocBuild.BuildGame", "-logFile", str(evidence / "editor.log")]
        code = unity.execute(command, evidence, args.timeout, "test")
        if code:
            raise ValueError(f"The game build failed with exit {code}")
        unity.validate_log(evidence / "editor.log", require_import=True)
        unity.keep_library(project, version)
        built = evidence / "test-data/player"
        executable = built / f"{NAME}.x86_64"
        if not executable.is_file() or not os.access(executable, os.X_OK):
            raise ValueError("The game executable is missing")
        manifest = build_poc.output_manifest(built)
        played = smoke(executable, evidence, args.timeout) if args.smoke else None
        install(built, args.output)
        unity.receipt(evidence, status="passed", target="StandaloneLinux64", editor_version=version,
                      output=str(args.output), output_manifest_sha256=manifest["sha256"], smoke=played)
        print(f"PASS: built the game{' and played the season in it' if args.smoke else ''}: {args.output / executable.name}")
        print(f"Evidence: {evidence}")
        return 0
    except (OSError, ValueError, subprocess.SubprocessError) as error:
        unity.receipt(evidence, status="failed", target="StandaloneLinux64", error=str(error))
        print(f"FAIL: {error}. Evidence: {evidence}", file=sys.stderr)
        return 1
    finally:
        if project.exists():
            shutil.rmtree(project)


if __name__ == "__main__":
    raise SystemExit(main())
