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


def verify_facade_docs(doc, tfm):
    # Minimum documented overload counts from the public facade contract.
    # Future intentional additions extend the contract, not the ignore list.
    expected = {
        "SqlCoreFacade": {
            "AnalyzeScript": 7,
            "ParseScript": 5,
            "CompileDdl": 1,
            "TryCompileDdl": 1,
            "CompileDdlBatch": 1,
            "TryCompileDdlBatch": 1,
            "PreviewDdl": 2,
            "TryPreviewDdl": 2,
            "CompileQuery": 7,
            "CompileDml": 6,
            "CompileQueryWithFacts": 2,
            "TryCompileQuery": 2,
            "TryCompileDml": 2,
        },
        "SqlCoreInspection": {
            "TryGetQueryFactsFromException": 1,
            "GetDeterminismFacts": 2,
            "GetQueryFacts": 2,
            "GetMutationFacts": 2,
        },
    }
    members = doc.findall("members/member")
    for owner, methods in expected.items():
        for name, minimum in methods.items():
            prefix = f"M:HsSqlCore.Compiler.{owner}.{name}("
            overloads = [item for item in members
                         if item.get("name", "").startswith(prefix)]
            require(len(overloads) >= minimum,
                    f"Missing documented {owner}.{name} overloads for {tfm}")
            for item in overloads:
                identity = item.get("name")
                for tag in ("summary", "returns"):
                    require(bool((item.findtext(tag) or "").strip()),
                            f"Missing {tag} in {identity} ({tfm})")
                # These entry points have only non-generic CLR parameter types.
                # Count the signature parameters and require non-empty named docs.
                signature = identity[len(prefix):-1]
                arity = 1 + signature.count(",") if signature else 0
                params = item.findall("param")
                require(len(params) == arity and
                        len({p.get("name") for p in params}) == arity and
                        all(p.get("name") and (p.text or "").strip() for p in params),
                        f"Incomplete parameter documentation in {identity} ({tfm})")


def verify(directory):
    package = one(directory, "HsSqlCore.Compiler.[0-9]*.nupkg")
    symbols = one(directory, "HsSqlCore.Compiler.[0-9]*.snupkg")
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
            require({d.get("id") for d in deps} == {"FSharp.Core", "HsSqlCore.Compiler.Abstractions"}
                    and len(deps) == 2 and all(d.get("version") for d in deps)
                    and all(d.get("version") == value("version") for d in deps
                            if d.get("id") == "HsSqlCore.Compiler.Abstractions"),
                    f"Unexpected runtime dependencies for {group.get('targetFramework')}")
        expected = set()
        expected_symbols = set()
        for tfm in ("net8.0", "net10.0"):
            prefix = f"lib/{tfm}/HsSqlCore.Compiler"
            dll, xml, pdb = prefix + ".dll", prefix + ".xml", prefix + ".pdb"
            expected.update((dll, xml))
            expected_symbols.add(pdb)
            require(dll in names and xml in names and pdb in symbol_names,
                    f"Missing assembly, XML documentation or symbols for {tfm}")
            require(archive.read(dll)[:2] == b"MZ", f"Invalid assembly for {tfm}")
            doc = ET.fromstring(archive.read(xml))
            require(doc.findtext("assembly/name") == "HsSqlCore.Compiler",
                    f"Incorrect XML documentation assembly for {tfm}")
            verify_facade_docs(doc, tfm)
            require(symbol_archive.read(pdb)[:4] == b"BSJB",
                    f"Expected portable PDB for {tfm}")
        require({name for name in names if name.startswith("lib/") and not name.endswith("/")} == expected,
                "Unexpected files under lib/")
        require({name for name in symbol_names if name.startswith("lib/") and not name.endswith("/")}
                == expected_symbols, "Unexpected symbol files under lib/")
        require(not any(name.startswith(("runtimes/", "build/", "buildTransitive/", "tools/", "contentFiles/", "ref/"))
                        for name in names), "Unexpected package assets")
    version = package.stem.removeprefix("HsSqlCore.Compiler.")
    for identity, dependencies in (("HsSqlCore.Compiler.Abstractions", set()),
                                    ("HsSqlCore.Compiler.Postgres.Pgvector", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.PgTrgm", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.Fuzzystrmatch", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.Unaccent", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.Cube", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.Earthdistance", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.Ltree", {"HsSqlCore.Compiler.Abstractions"}),
                                    ("HsSqlCore.Compiler.Postgres.Hstore", {"HsSqlCore.Compiler.Abstractions"})):
        path = directory / f"{identity}.{version}.nupkg"
        symbol_path = directory / f"{identity}.{version}.snupkg"
        require(path.is_file() and symbol_path.is_file(), f"Missing {identity} package or symbols")
        with ZipFile(path) as archive, ZipFile(symbol_path) as symbol_archive:
            require(archive.testzip() is None and symbol_archive.testzip() is None, f"Corrupt {identity} archive")
            manifests = [n for n in archive.namelist() if n.endswith('.nuspec')]
            require(len(manifests) == 1, f"Missing {identity} manifest")
            metadata = ET.fromstring(archive.read(manifests[0])).find('{*}metadata')
            require(metadata.findtext('{*}id') == identity and metadata.findtext('{*}version') == version,
                    f"Incorrect {identity} identity or version")
            groups = metadata.findall('{*}dependencies/{*}group')
            require({g.get('targetFramework') for g in groups} == {'net8.0', 'net10.0'}, f"Incorrect {identity} frameworks")
            for group in groups:
                deps = group.findall('{*}dependency')
                require(len(deps) == len(dependencies) and {d.get('id') for d in deps} == dependencies
                        and all(d.get('version') == version for d in deps), f"Incorrect {identity} dependencies")
            for tfm in ('net8.0', 'net10.0'):
                dll = f'lib/{tfm}/{identity}.dll'
                pdb = f'lib/{tfm}/{identity}.pdb'
                require(dll in archive.namelist() and archive.read(dll)[:2] == b'MZ', f"Missing {dll}")
                require(f'lib/{tfm}/{identity}.xml' in archive.namelist(), f"Missing {identity} XML docs")
                require(pdb in symbol_archive.namelist() and symbol_archive.read(pdb)[:4] == b'BSJB', f"Missing {pdb}")
    print(f"Verified all three packages and symbols at version {version}")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit("Usage: verify-compiler-package.py <package-directory>")
    verify(Path(sys.argv[1]))
