"""Assemble the static frontend, technical presentation and recorded demo in a clean directory."""
from pathlib import Path
import shutil
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
source = root / "web/dist/web/browser"
target = root / "publish"
if not (source / "index.html").is_file():
    sys.exit("Compila Angular desde web/ antes de empaquetar.")
subprocess.run(["dotnet", "run", "--project", "deploy/ScenarioCompiler", "-c", "Release", "--",
                "deploy/demo/generated/shift-v1.json"], cwd=root, check=True)
if target.is_symlink() or target.resolve() != root / "publish":
    sys.exit("Destino de empaquetado inesperado.")
if target.exists():
    shutil.rmtree(target)
shutil.copytree(source, target)
shutil.copytree(root / "presentacion", target / "presentacion")
(target/"media").mkdir()
for movie in sorted((root / "media").glob("*.mp4")):
    shutil.copy2(movie, target/"media"/movie.name)
