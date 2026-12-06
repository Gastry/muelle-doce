"""Assemble static assets from a local build or the verified Azure image."""
import argparse
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--azure-run", type=int, help="Descargar la web de esta publicación de GitHub Actions")
args = parser.parse_args()
source = root / "web/dist/web/browser"
target = root / "publish"
if args.azure_run:
    report = json.loads(subprocess.check_output(
        ["gh", "run", "view", str(args.azure_run), "--json", "workflowName,headSha,conclusion"], cwd=root))
    commit = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=root, text=True).strip()
    if report != dict(workflowName="Publicar en Azure Container Apps", headSha=commit, conclusion="success"):
        sys.exit("Elige una publicación de Azure correcta para el commit local.")
elif not (source / "index.html").is_file():
    sys.exit("Compila Angular desde web/ antes de empaquetar.")
subprocess.run(["dotnet", "run", "--project", "deploy/ScenarioCompiler", "-c", "Release", "--",
                "deploy/demo/generated/shift-v1.json"], cwd=root, check=True)
if target.is_symlink() or target.resolve() != root / "publish":
    sys.exit("Destino de empaquetado inesperado.")
with tempfile.TemporaryDirectory(dir=root) as temporary:
    bundle = Path(temporary) / "assets"
    if args.azure_run:
        subprocess.run(["gh", "run", "download", str(args.azure_run), "--name", "web-publica",
                        "--dir", str(bundle)], cwd=root, check=True)
    else:
        shutil.copytree(source, bundle)
        shutil.copytree(root / "presentacion", bundle / "presentacion")
        (bundle / "media").mkdir()
        for movie in sorted((root / "media").glob("*.mp4")):
            shutil.copy2(movie, bundle / "media" / movie.name)
    if not (bundle / "index.html").is_file() or not (bundle / "presentacion/index.html").is_file():
        sys.exit("Falta la portada de la aplicación o de la presentación en el paquete.")
    shutil.copy2(root / "deploy/demo/_headers", bundle / "_headers")
    if target.exists():
        shutil.rmtree(target)
    bundle.rename(target)
