"""Build slide figures and code excerpts from the actual xUnit TRX and Git revision."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET

parser = argparse.ArgumentParser()
parser.add_argument("reports", type=Path)
parser.add_argument("--commit", required=True)
parser.add_argument("--run", required=True, type=int)
parser.add_argument("--acceptance", type=Path, help="Artifact from the Docker acceptance job")
parser.add_argument("--acceptance-run", type=int)
args = parser.parse_args()
if bool(args.acceptance) != bool(args.acceptance_run):
    parser.error("--acceptance and --acceptance-run must be supplied together")
root = Path(__file__).resolve().parents[1]
results = ET.parse(args.reports / "recepcion.trx").findall(".//{*}UnitTestResult")
prior = ET.parse(args.reports / "historial-inicial.trx").find(".//{*}UnitTestResult")
assert results and all(r.get("outcome") == "Passed" for r in results)
assert prior is not None and prior.get("outcome") == "Failed"
failure = prior.findtext(".//{*}Message", "")
assert "Expected: 10" in failure and "Actual:   0" in failure
tests = {}
def add_excerpt(key, file, method, anchor, length):
    path = "server/Tests/" + file + ".cs"
    source = subprocess.check_output(["git", "show", f"{args.commit}:{path}"], cwd=root).decode().splitlines()
    method_line = next(i for i, line in enumerate(source) if method + "(" in line)
    start = next(i for i in range(method_line, len(source)) if anchor in source[i])
    tests[key] = {"name": method, "code": "\n".join(line.strip() for line in source[start:start+length]),
                  "url": f"https://github.com/Gastry/muelle-doce/blob/{args.commit}/{path}#L{method_line+1}"}
add_excerpt("race", "ReceptionHttpTests", "TwentyConcurrentScansProduceOneMovement", "Assert.Single(reports", 5)
add_excerpt("retry", "ReceptionHttpTests", "RetryAfterLostResponseRecoversFirstTimestamp", 'Assert.Equal("duplicate"', 3)
add_excerpt("history", "ReceptionHttpTests", "HistorialInicialTrazaCadaBultoRecibido", "Assert.Equal(10, scans.Length)", 5)
http_count = sum("HttpTests." in r.get("testName", "") for r in results)
domain_count = sum("PlannerTests." in r.get("testName", "") or "RulesTests." in r.get("testName", "") for r in results)
if http_count + domain_count != len(results):
    sys.exit("Hay una clase de pruebas sin clasificar para la presentación.")
data = {"total": len(results), "http": http_count, "domain": domain_count,
        "first": failure, "run": f"https://github.com/Gastry/muelle-doce/actions/runs/{args.run}",
        "commit": args.commit, "tests": tests}
if args.acceptance:
    contract = ET.parse(args.acceptance / "contrato.trx").findall(".//{*}UnitTestResult")
    browser = json.loads((args.acceptance / "navegador.json").read_text(encoding="utf-8-sig"))
    openapi = args.acceptance / "openapi.json"
    paths = json.loads(openapi.read_text(encoding="utf-8"))["paths"]
    if not contract or any(case.get("outcome") != "Passed" for case in contract):
        sys.exit("El arnés HTTP contiene fallos o carece de resultados.")
    if not (browser["passed"] and browser["webkit"] and browser["checks"]):
        sys.exit("Falta el recorrido de navegador verificado.")
    if "/api/sessions/{id}/shift/decisions" not in paths:
        sys.exit("El documento OpenAPI no describe el contrato de turnos.")
    add_excerpt("revision", "ShiftHttpTests", "ConcurrentDecisionsGiveOneWinnerAndOnePreconditionFailure", "using var rejected", 5)
    data.update(contract=len(contract), browser=len(browser["checks"]),
                acceptanceRun=f"https://github.com/Gastry/muelle-doce/actions/runs/{args.acceptance_run}")
    shutil.copyfile(openapi, root / "presentacion/aspnet-openapi.json")
(root/"presentacion/evidencia.js").write_text("window.receiptEvidence = " + json.dumps(data, ensure_ascii=False, indent=2) + ";\n", encoding="utf-8")
