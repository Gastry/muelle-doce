"""Verify that each role-labelled delivery in the current branch kept its scope."""
import subprocess
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
roles = {"interfaz", "api", "aceptacion", "video"}
commits = subprocess.check_output(["git", "log", "HEAD", "--format=%H%x09%s"], cwd=root, encoding="utf-8")
for line in commits.splitlines():
    revision, subject = line.split("\t", 1)
    role = subject.split(":", 1)[0]
    if role in roles:
        subprocess.run([sys.executable, root / "tools/scope.py", role, "--commit", revision], cwd=root, check=True)
