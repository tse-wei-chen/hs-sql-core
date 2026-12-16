#!/usr/bin/env python3
"""Validate the actual compiler package archives before restore or publish."""
import sys
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile


def require(condition, message):
    if not condition:
        raise ValueError(message)


def one(directory, pattern):
    paths = list(directory.glob(pattern))
    require(len(paths) == 1, f"Expected exactly one {pattern}, got {len(paths)}")
    return paths[0]


def verify(directory):
    package = one(directory, "HsSqlCore.Compiler.*.nupkg")
    symbols = one(directory, "HsSqlCore.Compiler.*.snupkg")
    require(package.stem == symbols.stem, "Package and symbols versions differ")
    with ZipFile(package) as archive, ZipFile(symbols) as symbol_archive:
        names = set(archive.namelist())
        symbol_names = set(symbol_archive.namelist())
        require(archive.testzip() is None and symbol_archive.testzip() is None,
                "Corrupt package or symbol archive")
        manifests = [name for name in names if name.endswith(".nuspec")]
        require(len(manifests) == 1, "Expected exactly one nuspec")
        root = ET.fromstring(archive.read(manifests[0]))
        metadata = root.find("{*}metadata")
        require(metadata is not None, "Missing nuspec metadata")
        def value(name):
            return metadata.findtext("{*}" + name)
        require(value("id") == "HsSqlCore.Compiler", "Unexpected package ID")
        require(package.stem == f"HsSqlCore.Compiler.{value('version')}",
                "Nuspec and package filename versions differ")
        require(value("readme") == "README.md" and "README.md" in names,
                "Missing packaged README")
        license_node = metadata.find("{*}license")
        require(license_node is not None and license_node.get("type") == "expression"
                and license_node.text == "Apache-2.0", "Missing Apache-2.0 license expression")
        repository = metadata.find("{*}repository")
        require(repository is not None and repository.get("type") == "git"
                and repository.get("url", "").rstrip("/") ==
                "https://github.com/tse-wei-chen/hs-sql-core.git",
                "Missing source repository metadata")
        groups = metadata.findall("{*}dependencies/{*}group")
        require(len(groups) == 2 and {g.get("targetFramework") for g in groups} ==
                {"net8.0", "net10.0"}, "Unexpected dependency target frameworks")
        for group in groups:
            deps = group.findall("{*}dependency")
            require(len(deps) == 1 and deps[0].get("id") == "FSharp.Core"
                    and bool(deps[0].get("version")),
                    f"Unexpected runtime dependencies for {group.get('targetFramework')}")
        expected = set()
        expected_symbols = set()
        for tfm in ("net8.0", "net10.0"):
            prefix = f"lib/{tfm}/HsSqlAgent.SqlCore"
            dll, xml, pdb = prefix + ".dll", prefix + ".xml", prefix + ".pdb"
            expected.update((dll, xml))
            expected_symbols.add(pdb)
            require(dll in names and xml in names and pdb in symbol_names,
                    f"Missing assembly, XML documentation or symbols for {tfm}")
            require(archive.read(dll)[:2] == b"MZ", f"Invalid assembly for {tfm}")
            doc = ET.fromstring(archive.read(xml))
            require(doc.findtext("assembly/name") == "HsSqlAgent.SqlCore",
                    f"Incorrect XML documentation assembly for {tfm}")
            require(symbol_archive.read(pdb)[:4] == b"BSJB",
                    f"Expected portable PDB for {tfm}")
        require({name for name in names if name.startswith("lib/") and not name.endswith("/")} == expected,
                "Unexpected files under lib/")
        require({name for name in symbol_names if name.startswith("lib/") and not name.endswith("/")}
                == expected_symbols, "Unexpected symbol files under lib/")
        require(not any(name.startswith(("runtimes/", "build/", "buildTransitive/", "tools/", "contentFiles/", "ref/"))
                        for name in names), "Unexpected package assets")
    print(f"Verified {package.name} and {symbols.name}: net8.0/net10.0, XML, portable PDB, metadata, FSharp.Core-only dependencies")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit("Usage: verify-compiler-package.py <package-directory>")
    verify(Path(sys.argv[1]))
