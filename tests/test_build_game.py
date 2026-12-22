import tempfile
import unittest
from pathlib import Path

from scripts import build_game


class BuildGameTests(unittest.TestCase):
    def setUp(self):
        self.temporary = tempfile.TemporaryDirectory()
        self.root = Path(self.temporary.name)

    def tearDown(self):
        self.temporary.cleanup()

    def test_result_needs_a_pass_without_problems(self):
        path = self.root / "season-result.txt"
        with self.assertRaisesRegex(ValueError, "no result"):
            build_game.read_result(path)
        path.write_text("status passed\nscenes 98\noutcomes MD-O01 SW-O01\n")
        self.assertEqual(build_game.read_result(path)["outcomes"], "MD-O01 SW-O01")
        path.write_text("status failed\nproblem Could not reach ren\n")
        with self.assertRaisesRegex(ValueError, "Could not reach ren"):
            build_game.read_result(path)

    def test_install_replaces_only_an_earlier_build(self):
        built = self.root / "player"
        (built / "TheCommonHouse_Data").mkdir(parents=True)
        (built / "TheCommonHouse.x86_64").write_text("new")
        (built / "build-editor-receipt.json").write_text("{}")
        output = self.root / "Builds/game"
        build_game.install(built, output)
        build_game.install(built, output)
        self.assertEqual((output / "TheCommonHouse.x86_64").read_text(), "new")
        self.assertFalse((output / "build-editor-receipt.json").exists())
        self.assertTrue(any((output / "licences").iterdir()))
        other = self.root / "documents"
        other.mkdir()
        (other / "letter.txt").write_text("keep")
        with self.assertRaisesRegex(ValueError, "Refusing"):
            build_game.install(built, other)
        self.assertEqual((other / "letter.txt").read_text(), "keep")


if __name__ == "__main__":
    unittest.main()
