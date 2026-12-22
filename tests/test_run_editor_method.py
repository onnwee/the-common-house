import hashlib
import json
from pathlib import Path
import tempfile
import unittest

from scripts import run_editor_method


class RefreshProvenanceTests(unittest.TestCase):
    def test_only_changed_generated_files_get_a_new_hash(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "probes.bytes").write_bytes(b"new")
            (root / "photo.png").write_bytes(b"edited by hand")
            manifest = root / run_editor_method.MANIFEST
            manifest.parent.mkdir(parents=True)
            manifest.write_text(json.dumps({"version": 1, "assets": [
                {"path": "probes.bytes", "kind": "generated", "sha256": "old"},
                {"path": "photo.png", "kind": "cc0", "sha256": "old"},
                {"path": "gone.bytes", "kind": "generated", "sha256": "old"},
            ]}))
            self.assertEqual(run_editor_method.refresh_provenance(root), ["probes.bytes"])
            hashes = [entry["sha256"] for entry in json.loads(manifest.read_text())["assets"]]
            self.assertEqual(hashes, [hashlib.sha256(b"new").hexdigest(), "old", "old"])


if __name__ == "__main__":
    unittest.main()
