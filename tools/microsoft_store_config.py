"""Generate the PC-only GDK manifest from the actual Partner Center identity."""
import argparse
import os
import re
import xml.etree.ElementTree as ET
from pathlib import Path

def identity():
    names = ("STORE_PACKAGE_NAME", "STORE_PUBLISHER", "STORE_PUBLISHER_DISPLAY_NAME",
             "STORE_ID", "STORE_PACKAGE_VERSION")
    values = [os.environ.get(k, "").strip() for k in names]
    for key, value in zip(names, values):
        if not value or any(ord(c) < 32 for c in value):
            raise ValueError(f"Missing or invalid {key}")
    name, publisher, display, store_id, version = values
    if not re.fullmatch(r"[A-Za-z0-9.-]{3,50}", name):
        raise ValueError("Use the exact Package/Identity/Name")
    if not publisher.startswith("CN="):
        raise ValueError("Use the full Package/Identity/Publisher starting with CN=")
    if not re.fullmatch(r"[A-Za-z0-9]{12}", store_id):
        raise ValueError("Use the 12-character Store ID, not the title ID")
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+\.0", version):
        raise ValueError("Version must have four numeric components and end in .0")
    if any(int(x) > 65535 for x in version.split(".")):
        raise ValueError("Version components must be <= 65535")
    return name, publisher, display, store_id, version

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--validate", action="store_true")
    ap.add_argument("--game-dir", type=Path)
    args = ap.parse_args()
    name, publisher, display, store_id, version = identity()
    if args.validate:
        print("Partner Center identity input format validated")
        return
    folder = args.game_dir
    if folder is None:
        ap.error("--game-dir is required")
    for file in ("Evergrove.exe", "UnityPlayer.dll"):
        if not (folder / file).is_file() or (folder / file).stat().st_size == 0:
            raise ValueError(f"Missing Windows build file: {file}")
    if not (folder / "Evergrove_Data").is_dir():
        raise ValueError("Unity game data folder missing")
    game = ET.Element("Game", configVersion="1")
    ET.SubElement(game, "Identity", Name=name, Publisher=publisher, Version=version)
    ET.SubElement(game, "StoreId").text = store_id.upper()
    resources = ET.SubElement(game, "Resources")
    for lang in ("en-US", "pt-BR", "es-ES", "ja-JP", "zh-CN"):
        ET.SubElement(resources, "Resource", Language=lang)
    exe = ET.SubElement(game, "ExecutableList")
    ET.SubElement(exe, "Executable", Name="Evergrove.exe", Id="Game")
    ET.SubElement(game, "ShellVisuals", DefaultDisplayName="Evergrove",
                  PublisherDisplayName=display, StoreLogo="StoreImages/StoreLogo.png",
                  Square150x150Logo="StoreImages/Logo.png",
                  Square44x44Logo="StoreImages/SmallLogo.png",
                  Description="Explore, farm and build a cozy island in Evergrove.",
                  BackgroundColor="#263C32", SplashScreenImage="StoreImages/SplashScreen.png")
    desktop = ET.SubElement(game, "DesktopRegistration")
    dependencies = ET.SubElement(desktop, "DependencyList")
    ET.SubElement(dependencies, "KnownDependency", Name="VC14")
    ET.SubElement(desktop, "ProcessorArchitecture").text = "x64"
    ET.indent(game)
    ET.ElementTree(game).write(folder / "MicrosoftGame.config", encoding="utf-8", xml_declaration=True)
    print("Generated PC-only MicrosoftGame.config (no Xbox service identifiers)")

if __name__ == "__main__":
    main()
