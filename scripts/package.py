#!/usr/bin/env python3
"""Validate and package the Release DLL for Hexium and Thunderstore."""

import hashlib
import json
import re
import struct
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate_metadata():
    manifest = json.loads((ROOT / "manifest.json").read_text(encoding="utf-8"))
    required = {"name", "version_number", "description", "website_url", "dependencies"}
    require(set(manifest) == required, "Manifest fields must match the shared store format.")
    name, version = manifest["name"], manifest["version_number"]
    require(re.fullmatch(r"[A-Za-z0-9_]{1,128}", name), "Invalid package name.")
    require(re.fullmatch(r"\d+\.\d+\.\d+", version), "Expected a Major.Minor.Patch version.")
    require(isinstance(manifest["description"], str) and 0 < len(manifest["description"]) <= 250,
            "Description must be 1–250 characters.")
    repo = "https://github.com/Kern3LP4niK/UnstablePortalsMetalTransport"
    require(manifest["website_url"] == repo, "The manifest must link to the GitHub repository.")
    require(manifest["dependencies"] == ["denikson-BepInExPack_Valheim-5.4.2350"],
            "The BepInEx minimum dependency must be explicit.")

    readme = (ROOT / "README.md").read_text(encoding="utf-8")
    require(repo + "/issues" in readme, "The README must link directly to GitHub Issues.")
    require(manifest["dependencies"][0] in readme, "The README must state the explicit dependency.")
    require("**Upgrading from 1.2.2:**" in readme, "Missing config-preservation instructions.")

    project = ET.parse(ROOT / f"{name}.csproj").getroot()
    require(project.findtext(".//Version") == version, "Project and manifest versions differ.")
    source = ROOT / "src" / f"{name}Plugin.cs"
    match = re.search(r'PluginVersion\s*=\s*"([^"]+)"', source.read_text(encoding="utf-8"))
    require(match is not None and match.group(1) == version, "Plugin and manifest versions differ.")

    icon = (ROOT / "icon.png").read_bytes()
    require(icon[:16] == b"\x89PNG\r\n\x1a\n\x00\x00\x00\rIHDR", "Icon is not a PNG with an IHDR header.")
    require(struct.unpack_from(">II", icon, 16) == (256, 256), "Icon must be exactly 256 by 256.")

    dll = ROOT / "bin" / "Release" / "net462" / f"{name}.dll"
    data = dll.read_bytes()
    require(data[:2] == b"MZ" and b"BSJB" in data, "Expected a compiled managed Windows DLL.")
    # The compiler emits a standard VS_FIXEDFILEINFO version resource in the PE.
    signature = struct.pack("<II", 0xFEEF04BD, 0x00010000)
    require(data.count(signature) == 1, "Expected one compiled DLL version resource.")
    file_ms, file_ls = struct.unpack_from("<II", data, data.index(signature) + 8)
    actual = (file_ms >> 16, file_ms & 65535, file_ls >> 16, file_ls & 65535)
    require(actual == tuple(map(int, version.split("."))) + (0,), "DLL and manifest versions differ.")
    inputs = list((ROOT / "src").glob("**/*.cs")) + [ROOT / f"{name}.csproj"]
    require(all(path.stat().st_mtime_ns <= dll.stat().st_mtime_ns for path in inputs),
            "DLL is older than its inputs. Run bash scripts/check.sh first.")
    return name, version, dll


def write_archive(path, files):
    temporary = path.with_suffix(".zip.tmp")
    expected = {archive_name: source.read_bytes() for archive_name, source in files.items()}
    try:
        with zipfile.ZipFile(temporary, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=9) as archive:
            for archive_name, data in sorted(expected.items()):
                # Fixed timestamps and permissions make identical inputs reproducible.
                info = zipfile.ZipInfo(archive_name, date_time=(1980, 1, 1, 0, 0, 0))
                info.create_system = 3
                info.external_attr = 0o100644 << 16
                info.compress_type = zipfile.ZIP_DEFLATED
                archive.writestr(info, data, compresslevel=9)
        with zipfile.ZipFile(temporary) as archive:
            require(archive.testzip() is None, "ZIP integrity check failed.")
            require(len(archive.namelist()) == len(expected) and set(archive.namelist()) == set(expected),
                    "Unexpected ZIP entries.")
            require(all(archive.read(name) == data for name, data in expected.items()),
                    "ZIP contents differ from the validated inputs.")
        temporary.replace(path)
    finally:
        temporary.unlink(missing_ok=True)
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    name, version, dll = validate_metadata()
    output = ROOT / "dist"
    output.mkdir(exist_ok=True)
    docs = {file: ROOT / file for file in
            ["manifest.json", "README.md", "CHANGELOG.md", "icon.png", "LICENSE", "VALIDATION.md"]}
    compiled = dict(docs)
    compiled[f"BepInEx/plugins/{name}/{name}.dll"] = dll
    source = dict(docs)
    for file in [f"{name}.csproj", "build.ps1", "NuGet.Config", ".gitignore"]:
        source[file] = ROOT / file
    for directory in ["src", "tests", "scripts"]:
        for path in sorted((ROOT / directory).rglob("*")):
            if path.is_file() and path.suffix in {".cs", ".csproj", ".sh", ".py"} and not any(
                    part in {"bin", "obj", "__pycache__"} for part in path.relative_to(ROOT).parts):
                source[path.relative_to(ROOT).as_posix()] = path
    checksums = []
    for filename, files in [(f"{name}-{version}.zip", compiled),
                            (f"{name}-{version}-source.zip", source)]:
        path = output / filename
        checksum = write_archive(path, files)
        checksums.append(f"{checksum}  {filename}\n")
        print(f"Validated {path.relative_to(ROOT)} ({path.stat().st_size:,} bytes, {len(files)} files)")
    (output / "SHA256SUMS").write_text("".join(checksums), encoding="utf-8")


if __name__ == "__main__":
    main()
