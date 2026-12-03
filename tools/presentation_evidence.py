"""Refresh the README, slide figures, C# excerpts and OpenAPI from a verified release."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import xml.etree.ElementTree as ET
from check_docs import acceptance_counts, END, published_readme, server_counts, START

parser = argparse.ArgumentParser()
parser.add_argument("reports", type=Path)
parser.add_argument("--commit", required=True)
parser.add_argument("--run", required=True, type=int)
parser.add_argument("--acceptance", required=True, type=Path, help="Artifact from the Docker acceptance job")
parser.add_argument("--acceptance-run", required=True, type=int)
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
prior = ET.parse(args.reports / "historial-inicial.trx").find(".//{*}UnitTestResult")
if prior is None or prior.get("outcome") != "Failed":
    raise ValueError("Falta el resultado de la regresión histórica.")
failure = prior.findtext(".//{*}Message", "")
if "Expected: 10" not in failure or "Actual:   0" not in failure:
    raise ValueError("El fallo histórico difiere de la aserción documentada.")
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
data = {**server_counts(args.reports / "recepcion.trx"),
        "first": failure, "run": f"https://github.com/Gastry/muelle-doce/actions/runs/{args.run}",
        "commit": args.commit, "tests": tests}
openapi = args.acceptance / "openapi.json"
paths = json.loads(openapi.read_text(encoding="utf-8"))["paths"]
if "/api/sessions/{id}/shift/decisions" not in paths:
    raise ValueError("El documento OpenAPI no describe el contrato de turnos.")
add_excerpt("revision", "ShiftHttpTests", "ConcurrentDecisionsGiveOneWinnerAndOnePreconditionFailure", "using var rejected", 5)
data.update(**acceptance_counts(args.acceptance),
            acceptanceRun=f"https://github.com/Gastry/muelle-doce/actions/runs/{args.acceptance_run}")
readme = root / "README.md"
content = readme.read_text(encoding="utf-8")
if content.count(START) != 1 or content.count(END) != 1 or content.index(START) > content.index(END):
    raise ValueError("No se encuentra el bloque de evidencia en README.md.")
before, _, remaining = content.partition(START)
_, _, after = remaining.partition(END)
readme.write_text(before + published_readme(data) + after, encoding="utf-8")
shutil.copyfile(openapi, root / "presentacion/aspnet-openapi.json")
(root/"presentacion/evidencia.js").write_text("window.receiptEvidence = " + json.dumps(data, ensure_ascii=False, indent=2) + ";\n", encoding="utf-8")
