"""Check Muelle Doce's published documentation against source files and CI reports."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
from urllib.parse import unquote, urlsplit
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
DECK = ROOT / "presentacion"
START, END = "<!-- evidencia:inicio -->", "<!-- evidencia:fin -->"


def published_readme(data):
    return (f"{START}\nLa [suite del servidor]({data['run']}) superó {data['total']} casos xUnit, "
            f"{data['domain']} de dominio y {data['http']} de integración con SQL Server. "
            f"En la [aceptación independiente]({data['acceptanceRun']}) pasaron {data['contract']} casos HTTP "
            f"y {data['browser']} comprobaciones de navegador con Chromium y WebKit.\n{END}")


def passed_cases(trx):
    results = ET.parse(trx).findall(".//{*}UnitTestResult")
    if not results or any(result.get("outcome") != "Passed" for result in results):
        raise ValueError(f"{trx}: se esperaba una suite completa y superada.")
    return [result.attrib["testName"] for result in results]


def server_counts(trx):
    names = passed_cases(trx)
    http = sum("HttpTests." in name for name in names)
    domain = sum("PlannerTests." in name or "RulesTests." in name for name in names)
    if http + domain != len(names):
        raise ValueError(f"{trx}: hay casos sin clasificar.")
    return dict(total=len(names), domain=domain, http=http)


def acceptance_counts(directory):
    browser = json.loads((directory / "navegador.json").read_text(encoding="utf-8-sig"))
    if not (browser["passed"] and browser["webkit"] and browser["checks"]):
        raise ValueError("Se necesita un recorrido completo con Chromium y WebKit.")
    catalog = json.loads((directory / "shift-v1.json").read_text(encoding="utf-8"))
    return dict(contract=len(passed_cases(directory / "contrato.trx")), browser=len(browser["checks"]),
                schedules=len(catalog["states"]), transitions=catalog["transitions"])


def check_links():
    tracked = subprocess.check_output(["git", "ls-files", "-z", "--", "*.md"], cwd=ROOT).decode().split("\0")
    for name in filter(None, tracked):
        doc = ROOT / name
        for href in re.findall(r"\[[^\]\n]+\]\(([^)\s]+)\)", doc.read_text(encoding="utf-8")):
            target = urlsplit(href)
            if not target.scheme and not target.netloc and target.path:
                if not (doc.parent / unquote(target.path)).exists():
                    raise ValueError(f"Enlace local roto en {name}: {href}")


def check_operations(schema):
    methods = {"get", "post", "put", "patch", "delete", "head", "options", "trace"}
    expected = {f"{method.upper()} {path}" for path, operations in schema["paths"].items()
                for method in operations if method in methods}
    documented = set()
    for name in ("SPEC.md", "TURNO.md"):
        content = (ROOT / name).read_text(encoding="utf-8")
        documented.update(re.findall(r"^\| `([A-Z]+ /[^`]+)` \|", content, re.MULTILINE))
    if documented != expected:
        raise ValueError(f"Las operaciones de las especificaciones difieren de OpenAPI: {sorted(documented ^ expected)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sql-report", type=Path)
    parser.add_argument("--acceptance", type=Path)
    args = parser.parse_args()
    raw = (DECK / "evidencia.js").read_text(encoding="utf-8").strip()
    data = json.loads(raw.removeprefix("window.receiptEvidence = ").removesuffix(";"))
    readme = (ROOT / "README.md").read_text(encoding="utf-8")
    if readme.count(START) != 1 or readme.count(END) != 1 or published_readme(data) not in readme:
        raise ValueError("Regenera el bloque de evidencia del README desde los resultados de CI.")
    film = ROOT / "media/recorrido.mp4"
    proof = json.loads(film.with_suffix(".evidencia.json").read_text(encoding="utf-8"))
    if proof["shown"] != f"{data['total']}/{data['total']}" or proof["sha256"] != hashlib.sha256(film.read_bytes()).hexdigest():
        raise ValueError("Regenera el vídeo de recepción y su registro con los resultados del servidor.")
    check_links()
    snapshot = json.loads((DECK / "aspnet-openapi.json").read_text(encoding="utf-8"))
    check_operations(snapshot)
    measured = {}
    if args.sql_report:
        measured.update(server_counts(args.sql_report))
    if args.acceptance:
        measured.update(acceptance_counts(args.acceptance))
        live = json.loads((args.acceptance / "openapi.json").read_text(encoding="utf-8"))
        # Kestrel advertises the host that served the request.
        for schema in (live, snapshot):
            schema.pop("servers", None)
        if live != snapshot:
            raise ValueError("El OpenAPI publicado difiere del exportado por el contenedor.")
    for field, value in measured.items():
        if data.get(field) != value:
            raise ValueError(f"Evidencia desactualizada: {field} publicado={data.get(field)}, comprobado={value}.")
    print("Documentación verificada con las especificaciones, los enlaces y la evidencia disponible.")


if __name__ == "__main__":
    main()
