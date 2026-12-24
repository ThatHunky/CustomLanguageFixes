"""Пакує реліз-zip модів: усі або лише ті, чия назва починається з аргументу
(python -X utf8 tools/pack_releases.py UKRUTILITIES).

ТІЛЬКИ python zipfile: PowerShell Compress-Archive пише backslash-шляхи, які
Android розпаковує у битi файли "Dir\\file" — SMAPI такий мод ігнорує.
"""
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
packed: list[str] = []


def pack(zip_name: str, folder: str, entries: list[tuple[str, str]]) -> None:
    if len(sys.argv) > 1 and not zip_name.startswith(sys.argv[1]):
        return
    # до відкриття zip: режим "w" одразу обнуляє вже наявний реліз
    missing = [disk for disk, _ in entries if not (ROOT / disk).is_file()]
    if missing:
        sys.exit(f"{zip_name}: спершу збери мод, нема {missing}")
    out = ROOT / "releases" / zip_name
    out.parent.mkdir(exist_ok=True)
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        for disk, arc in entries:
            z.write(ROOT / disk, f"{folder}/{arc}")
    with zipfile.ZipFile(out) as z:
        names = z.namelist()
        assert all("\\" not in n for n in names), f"backslash у шляхах: {names}"
        packed.append(out.name)
        print(f"packed: {out.name}")
        for n in names:
            print("   ", n)


pack("CustomLanguageFixes-2.3.0.zip", "CustomLanguageFixes", [
    ("src/CustomLanguageFixes/bin/Release/net9.0/CustomLanguageFixes.dll", "CustomLanguageFixes.dll"),
    ("src/CustomLanguageFixes/manifest.json", "manifest.json"),
    ("src/CustomLanguageFixes/i18n/default.json", "i18n/default.json"),
    ("src/CustomLanguageFixes/i18n/uk.json", "i18n/uk.json"),
])
pack("CustomLanguageBundleFix-1.2.0.zip", "CustomLanguageBundleFix", [
    ("src/CustomLanguageBundleFix/bin/Release/net6.0/CustomLanguageBundleFix.dll", "CustomLanguageBundleFix.dll"),
    ("src/CustomLanguageBundleFix/manifest.json", "manifest.json"),
    ("src/CustomLanguageBundleFix/i18n/default.json", "i18n/default.json"),
    ("src/CustomLanguageBundleFix/i18n/uk.json", "i18n/uk.json"),
])
# тека UKRUTILITIES — як у старого мода, щоб нова версія лягла поверх, а не поруч
pack("UKRUTILITIES-2.0.0.zip", "UKRUTILITIES", [
    ("src/UkrUtilities/bin/Release/net6.0/UkrUtilities.dll", "UkrUtilities.dll"),
    ("src/UkrUtilities/manifest.json", "manifest.json"),
    ("src/UkrUtilities/i18n/default.json", "i18n/default.json"),
    ("src/UkrUtilities/i18n/uk.json", "i18n/uk.json"),
    ("src/UkrUtilities/assets/children_male.txt", "assets/children_male.txt"),
    ("src/UkrUtilities/assets/children_female.txt", "assets/children_female.txt"),
    ("src/UkrUtilities/assets/animals_male.txt", "assets/animals_male.txt"),
    ("src/UkrUtilities/assets/animals_female.txt", "assets/animals_female.txt"),
    ("src/UkrUtilities/assets/animals_neutral.txt", "assets/animals_neutral.txt"),
])

if not packed:
    sys.exit(f"Нічого не спаковано: нема мода з назвою на «{sys.argv[1]}» (регістр важливий)")
