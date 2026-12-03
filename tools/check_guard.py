"""Exercise scope.py against an actual isolated Git index."""
import os
from pathlib import Path
import subprocess
import sys
import tempfile


guard = Path(__file__).with_name("scope.py").resolve()
with tempfile.TemporaryDirectory() as work:
    env = {**os.environ, "GIT_INDEX_FILE": str(Path(work, "test.index"))}
    subprocess.run(["git", "init", "-q"], cwd=work, env=env, check=True)
    Path(work, "server").mkdir()
    Path(work, "server", "Receipt.cs").write_text("// test fixture\n")
    subprocess.run(["git", "add", "server"], cwd=work, env=env, check=True)
    subprocess.run([sys.executable, guard, "api"], cwd=work, env=env, check=True)
    Path(work, "SPEC.md").write_text("Altered acceptance criterion\n")
    subprocess.run(["git", "add", "SPEC.md"], cwd=work, env=env, check=True)
    result = subprocess.run([sys.executable, guard, "api"], cwd=work, env=env, capture_output=True)
    if result.returncode == 0 or b"SPEC.md" not in result.stderr:
        raise SystemExit("El arnés aceptó una modificación del contrato.")
    print("Cambio a SPEC.md rechazado en el índice aislado.")
