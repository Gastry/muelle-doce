"""Assemble the static frontend, technical presentation and recorded demo in a clean directory."""
from pathlib import Path
import shutil
import sys

root = Path(__file__).resolve().parents[1]
source = root / "web/dist/web/browser"
target = root / "publish"
if not (source / "index.html").is_file():
    sys.exit("Compila Angular desde web/ antes de empaquetar.")
if target.is_symlink() or target.resolve() != root / "publish":
    sys.exit("Destino de empaquetado inesperado.")
if target.exists():
    shutil.rmtree(target)
shutil.copytree(source, target)
shutil.copytree(root / "presentacion", target / "presentacion")
movie = root / "media/recorrido.mp4"
if movie.is_file():
    (target/"media").mkdir()
    shutil.copy2(movie, target/"media"/movie.name)
