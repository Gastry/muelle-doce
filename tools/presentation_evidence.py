"""Build slide figures and code excerpts from the actual xUnit TRX and Git revision."""
import argparse
import json
from pathlib import Path
import subprocess
import sys
import xml.etree.ElementTree as ET

parser = argparse.ArgumentParser()
parser.add_argument("reports", type=Path)
parser.add_argument("--commit", required=True)
parser.add_argument("--run", required=True, type=int)
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
results = ET.parse(args.reports / "recepcion.trx").findall(".//{*}UnitTestResult")
prior = ET.parse(args.reports / "historial-inicial.trx").find(".//{*}UnitTestResult")
assert results and all(r.get("outcome") == "Passed" for r in results)
assert prior is not None and prior.get("outcome") == "Failed"
failure = prior.findtext(".//{*}Message", "")
assert "Expected: 10" in failure and "Actual:   0" in failure
path = "server/Tests/ReceptionHttpTests.cs"
source = subprocess.check_output(["git", "show", f"{args.commit}:{path}"], cwd=root).decode().splitlines()
tests = {}
for key, method, anchor, length in [
    ("race", "TwentyConcurrentScansProduceOneMovement", "Assert.Single(reports", 5),
    ("retry", "RetryAfterLostResponseRecoversFirstTimestamp", 'Assert.Equal("duplicate"', 3),
    ("history", "HistorialInicialTrazaCadaBultoRecibido", "Assert.Equal(10, scans.Length)", 5),
]:
    method_line = next(i for i, line in enumerate(source) if method + "(" in line)
    start = next(i for i in range(method_line, len(source)) if anchor in source[i])
    tests[key] = {"name": method, "code": "\n".join(line.strip() for line in source[start:start+length]),
                  "url": f"https://github.com/Gastry/muelle-doce/blob/{args.commit}/{path}#L{method_line+1}"}
http_count = sum("HttpTests." in r.get("testName", "") for r in results)
domain_count = sum("PlannerTests." in r.get("testName", "") or "RulesTests." in r.get("testName", "") for r in results)
if http_count + domain_count != len(results):
    sys.exit("Hay una clase de pruebas sin clasificar para la presentación.")
data = {"total": len(results), "http": http_count, "domain": domain_count,
        "first": failure, "run": f"https://github.com/Gastry/muelle-doce/actions/runs/{args.run}",
        "commit": args.commit, "tests": tests}
(root/"presentacion/evidencia.js").write_text("window.receiptEvidence = " + json.dumps(data, ensure_ascii=False, indent=2) + ";\n", encoding="utf-8")
