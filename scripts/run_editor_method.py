#!/usr/bin/env python3
"""Run explicit Editor methods on a disposable copy and optionally copy generated sources back.

Use for one-time configuration and scene generation. The copy-back step replaces only
Assets/, Packages/, and ProjectSettings/ in this checkout; review the Git diff afterwards.
"""
import argparse
import hashlib
import json
import shutil
import sys

try:
    from . import unity_common as unity
except ImportError:
    import unity_common as unity

SOURCES = ["Assets", "Packages", "ProjectSettings"]
MANIFEST = "docs/development/asset-provenance.json"


def refresh_provenance(root):
    """Records the new hash of every generated file that this run wrote again."""
    manifest = json.loads((root / MANIFEST).read_text(encoding="utf-8"))
    changed = []
    for entry in manifest["assets"]:
        path = root / entry["path"]
        if entry["kind"] != "generated" or not path.is_file():
            continue
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        if digest != entry["sha256"]:
            entry["sha256"] = digest
            changed.append(entry["path"])
    if changed:
        (root / MANIFEST).write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    return changed


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("methods", nargs="+", help="Fully qualified static methods, run in separate Editor sessions.")
    parser.add_argument("--editor")
    parser.add_argument("--timeout", type=int, default=900)
    parser.add_argument("--copy-back", action="store_true", help="Replace checkout sources with the generated copy.")
    args = parser.parse_args(argv)
    evidence = unity.new_evidence("editor-method")
    project = evidence / "project"
    try:
        editor, version = unity.resolve_editor(explicit=args.editor)
        unity.record_source(evidence, unity.snapshot(unity.ROOT, project))
        unity.restore_library(project, version)
        for index, method in enumerate(args.methods):
            log = evidence / f"editor-{index}.log"
            command = [str(editor), "-batchmode", "-quit", "-force-vulkan", "-projectPath", str(project),
                       "-executeMethod", method, "-logFile", str(log)]
            code = unity.execute(command, evidence, args.timeout, "development")
            if code:
                raise ValueError(f"{method} failed with exit {code}")
            unity.validate_log(log, require_import=True)
        unity.keep_library(project, version)
        if args.copy_back:
            for name in SOURCES:
                shutil.rmtree(unity.ROOT / name)
                shutil.copytree(project / name, unity.ROOT / name, symlinks=False)
            refresh_provenance(unity.ROOT)
        unity.receipt(evidence, status="passed", editor_version=version, methods=args.methods, copied_back=args.copy_back)
        print(f"PASS: {', '.join(args.methods)}. Evidence: {evidence}")
        return 0
    except (OSError, ValueError) as error:
        unity.receipt(evidence, status="failed", error=str(error))
        print(f"FAIL: {error}. Evidence: {evidence}", file=sys.stderr)
        return 1
    finally:
        if project.exists():
            shutil.rmtree(project)


if __name__ == "__main__":
    raise SystemExit(main())
