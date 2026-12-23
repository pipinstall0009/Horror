"""Check local Markdown links in the documentation and project entry points."""
from pathlib import Path
import re
import sys
from urllib.parse import unquote

ROOT = Path(__file__).resolve().parents[2]
LINK = re.compile(r"\]\(([^\n)]+)\)")
EXTERNAL = re.compile(r"^(?:[a-zA-Z][\w+.-]*:|#|/|<)")


def main() -> int:
    files = list((ROOT / "docs").rglob("*.md"))
    files.extend(ROOT / name for name in ("README.md", "AGENTS.md"))
    errors = []
    for file in files:
        if "archive" in file.relative_to(ROOT).parts:
            continue
        for line_number, line in enumerate(file.read_text(encoding="utf-8-sig").splitlines(), 1):
            for target in LINK.findall(line):
                if EXTERNAL.match(target):
                    continue
                path = unquote(target.split("#", 1)[0])
                if path and not (file.parent / path).exists():
                    errors.append(f"{file.relative_to(ROOT)}:{line_number} -> {target}")
    for error in errors:
        print(error)
    print(f"Broken local links: {len(errors)}")
    return int(bool(errors))


if __name__ == "__main__":
    sys.exit(main())
