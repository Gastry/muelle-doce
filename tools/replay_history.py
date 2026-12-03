"""Reproduce the original missing scan events in an isolated copy using SQL Server."""
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parents[1]
original = subprocess.check_output(["git", "show", "5100fce:server/Api/ReceptionStore.cs"], cwd=root)
artifacts = root / "artifacts"
artifacts.mkdir(exist_ok=True)
case = "HistorialInicialTrazaCadaBultoRecibido"
with tempfile.TemporaryDirectory() as work:
    server = Path(work) / "server"
    shutil.copytree(root / "server", server, ignore=shutil.ignore_patterns("bin", "obj", "TestResults"))
    (server / "Api/ReceptionStore.cs").write_bytes(original)
    run = subprocess.run(["dotnet", "test", str(server / "Tests"), "-c", "Release", "--filter",
                          f"FullyQualifiedName~{case}", "--logger", "trx;LogFileName=historial-inicial.trx",
                          "--results-directory", str(artifacts)])
    trx = ET.parse(artifacts / "historial-inicial.trx")
    results = trx.findall(".//{*}UnitTestResult")
    if run.returncode != 1 or len(results) != 1 or results[0].get("outcome") != "Failed":
        sys.exit("El arnés esperaba exactamente un fallo en la revisión histórica.")
    message = results[0].findtext(".//{*}Message", "")
    if case not in results[0].get("testName", "") or "Assert." not in message:
        sys.exit("Se produjo un error distinto a la aserción esperada.")
    print("Regresión observada en la revisión 5100fce:", message)
