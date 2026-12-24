#!/usr/bin/env python3
"""Exercise the real governance CLI on minimal complete three-pair fixtures."""
import json
import subprocess
import tempfile
from pathlib import Path

PROVIDERS = ("Sqlite", "MsSqlServer", "MySQL", "Postgres", "Oracle", "Firebird")
CASES = ("query-filter-order", "query-cte", "dml-update", "dml-delete",
         "dml-insert", "query-union", "query-derived-32", "query-scalar-32")


def run_case(label, modify, expected_error=None):
    with tempfile.TemporaryDirectory(prefix="sqlcore-perf-gate-") as folder:
        for side in ("base", "head"):
            for round_number in range(1, 4):
                report = {
                    "schemaVersion": 2, "framework": ".NET 10 fixture",
                    "os": "Linux fixture", "processArchitecture": "X64",
                    "iterations": 500, "warmup": 20,
                    "results": [
                        {"Provider": provider, "Case": case, "Iterations": 500,
                         "MeanMicroseconds": 100, "P95Microseconds": 110,
                         "MeanAllocatedBytes": 100000, "OutputDigest": "a" * 64}
                        for provider in PROVIDERS for case in CASES
                    ],
                }
                modify(report, side)
                Path(folder, f"{side}-{round_number}.json").write_text(
                    json.dumps(report), encoding="utf-8")
        result = subprocess.run(
            ["dotnet", "run", "-c", "Release", "-f", "net10.0", "--no-build",
             "--project", "tools/HsSqlAgent.TestGovernance", "--",
             "perf-compare", "--directory", folder],
            capture_output=True, text=True, check=False)
        output = result.stdout + result.stderr
        if expected_error is None:
            assert result.returncode == 0, f"{label}: {output}"
        else:
            assert result.returncode != 0 and expected_error in output, f"{label}: {output}"
        print(f"Passed: {label}")


def regression(report, side):
    if side == "head":
        # 100000 * 1.05 + 1024 = 106024. A one-byte excess must fail.
        report["results"][0]["MeanAllocatedBytes"] = 106025


def cte_regression(metric, value):
    def modify(report, side):
        if side == "head":
            row = next(r for r in report["results"]
                       if r["Provider"] == "Sqlite" and r["Case"] == "query-cte")
            row[metric] = value
    return modify


def missing_digest(report, side):
    # Identically missing digests used to pass the equality check.
    report["results"][0].pop("OutputDigest")


def missing_runtime(report, side):
    report.pop("framework")


def changed_digest(report, side):
    if side == "head":
        report["results"][0]["OutputDigest"] = "b" * 64


if __name__ == "__main__":
    run_case("complete equal reports", lambda report, side: None)
    run_case("allocation regression", regression, "MeanAllocatedBytes exceeds")
    run_case("CTE mean regression", cte_regression("MeanMicroseconds", 351),
             "(Sqlite, query-cte): MeanMicroseconds exceeds")
    run_case("CTE P95 regression", cte_regression("P95Microseconds", 431),
             "(Sqlite, query-cte): P95Microseconds exceeds")
    run_case("missing digest", missing_digest, "Missing or invalid typed output digest")
    run_case("missing runtime", missing_runtime, "Missing runtime setting framework")
    run_case("changed SQL or parameter digest", changed_digest, "emitted SQL/typed parameter values changed")
