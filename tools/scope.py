"""Verify the complete staged diff before accepting an agent delivery."""
import argparse
from pathlib import PurePosixPath
import subprocess


ROOTS = {"interfaz": "web", "api": "server", "aceptacion": "qa", "video": "media"}


def violations(role, names):
    root = ROOTS[role]
    return [name for name in names if PurePosixPath(name).parts[:1] != (root,)]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("role", choices=ROOTS)
    parser.add_argument("--commit", help="Inspect a recorded commit instead of the Git index")
    args = parser.parse_args()
    options = ["--name-only", "--no-renames", "-z"]
    command = (["git", "diff-tree", "--root", "--no-commit-id", "-r", *options, args.commit]
               if args.commit else ["git", "diff", "--cached", *options])
    paths = subprocess.check_output(command).decode("utf-8").split("\0")
    names = [name for name in paths if name]
    denied = violations(args.role, names)
    if not names:
        raise SystemExit("Sin cambios para revisar.")
    if denied:
        raise SystemExit("Entrega fuera del alcance asignado: " + ", ".join(denied))
    print(f"{args.role}: {len(names)} archivos dentro de {ROOTS[args.role]}/")


if __name__ == "__main__":
    main()
