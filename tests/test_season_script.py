"""The playable season says what the reviewed scripts say, line for line."""
from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = [*sorted((ROOT / "docs/design/episodes").glob("*/script.md")), ROOT / "docs/design/season-01-transition-scenes.md"]
SEASON = ROOT / "Assets/CommonHouse/Story/Resources/Season"
ROW = re.compile(r"^\| (?:[A-Z]{2}-T\d+ / )?([A-Z]{2}-L\d+) \| [^|]+ \| (.+?) \|$", re.M)
INLINE = re.compile(r"\b([A-Z]{2}-L\d+)(?:, [A-Z][a-z]+)?: \"([^\"]+)\"")
SPOKEN = re.compile(r"^\s*([A-Za-z][A-Za-z' ]*?)(?: \([^)]+\))? \[([A-Z]{2}-L\d+)\]: (.+)$", re.M)
OPTION = re.compile(r"^\s*[*+] \[([A-Z]{2}-L\d+)\] (.+?)(?: \{[^}]+\})?$", re.M)


# The script leaves the former company's name open, so the game's recording does not say one.
OPEN = {"IN-L101"}


def scripted():
    texts = [path.read_text(encoding="utf-8") for path in SCRIPTS]
    return {match[1]: match[2] for pattern in (INLINE, ROW) for text in texts for match in pattern.finditer(text)}


def played():
    lines = {}
    for path in SEASON.glob("*.txt"):
        text = path.read_text(encoding="utf-8")
        for key, words in [(m[2], m[3]) for m in SPOKEN.finditer(text)] + [(m[1], m[2]) for m in OPTION.finditer(text)]:
            lines.setdefault(key, set()).add(words)
    return lines


class SeasonScriptTests(unittest.TestCase):
    maxDiff = None

    def test_every_scripted_line_is_in_the_game_unchanged(self):
        script, game = scripted(), played()
        self.assertGreater(len(script), 200)
        self.assertEqual({key: words for key, words in script.items() if key not in OPEN and game.get(key) != {words}}, {})

    def test_the_game_has_no_line_id_the_scripts_lack(self):
        self.assertEqual(sorted(set(played()) - set(scripted())), [])


if __name__ == "__main__":
    unittest.main()
