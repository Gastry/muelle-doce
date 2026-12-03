"""Aceptación de Muelle Doce por HTTP. Solo biblioteca estándar de Python 3.10+."""
import argparse
from collections import Counter
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timedelta, timezone
import json
from pathlib import Path
import sys
import threading
import time
import unittest
from urllib import error, request
from uuid import uuid4


class API:
    def __init__(self, base):
        self.base = base.rstrip("/") + "/api"

    def call(self, method, path, body=None):
        payload = None if body is None else json.dumps(body).encode()
        headers = {"Accept": "application/json", "User-Agent": "MuelleDoce-Acceptance/1.0 (+https://github.com/Gastry/muelle-doce)"}
        if payload is not None:
            headers["Content-Type"] = "application/json"
        query = request.Request(self.base + path, data=payload, method=method, headers=headers)
        try:
            result = request.urlopen(query, timeout=30)
        except error.HTTPError as response:
            result = response
        with result:
            contents = result.read()
            try:
                data = json.loads(contents)
            except ValueError as exc:
                raise AssertionError(f"{method} {path}: HTTP {result.status}, respuesta sin JSON") from exc
            return result.status, data


class Recepcion(unittest.TestCase):
    api: API

    def session(self):
        status, snap = self.api.call("POST", "/sessions")
        self.assertEqual(status, 201)
        return snap

    def snapshot(self, session_id):
        status, snap = self.api.call("GET", f"/sessions/{session_id}")
        self.assertEqual(status, 200)
        return snap

    def scan(self, session_id, code="MD-011", condition="ok", **fields):
        return self.api.call("POST", f"/sessions/{session_id}/scans",
                             {"code": code, "condition": condition, **fields})

    def close(self, session_id, note=""):
        return self.api.call("POST", f"/sessions/{session_id}/close", {"note": note})

    def expect_error(self, response, expected):
        status, body = response
        self.assertEqual(status, expected, body)
        self.assertIsInstance(body.get("message"), str)
        self.assertTrue(body["message"].strip())

    def valid_scan(self, response, outcome):
        status, body = response
        self.assertEqual(status, 200, body)
        self.assertEqual(body["outcome"], outcome)
        self.assertIn("session", body)
        return body["session"]

    def check_time(self, at):
        instant = datetime.fromisoformat(at.replace("Z", "+00:00"))
        self.assertEqual(instant.utcoffset(), timedelta(0))
        return instant

    def test_instantanea_inicial(self):
        """Doce etiquetas ordenadas y diez bultos recibidos, con fechas UTC."""
        initial = self.session()
        self.assertEqual(self.snapshot(initial["id"]), initial)
        self.assertEqual(initial["reference"], "REC-042")
        self.assertEqual((initial["expected"], initial["received"], initial["damaged"]), (12, 10, 0))
        self.assertIs(initial["closed"], False)
        self.assertEqual(initial["closeNote"], "")
        self.assertEqual([p["code"] for p in initial["parcels"]], [f"MD-{i:03}" for i in range(1, 13)])
        for i, parcel in enumerate(initial["parcels"]):
            self.assertEqual(parcel["note"], "")
            self.assertEqual(parcel["condition"], "ok" if i < 10 else "pending")
            if i < 10:
                self.check_time(parcel["at"])
            else:
                self.assertIsNone(parcel["at"])
        dates = [self.check_time(ev["at"]) for ev in initial["events"]]
        self.assertEqual(dates, sorted(dates, reverse=True))
        self.assertTrue(any(ev["kind"] == "opened" for ev in initial["events"]))

    def test_aislamiento(self):
        """Una sesión nueva mantiene su inventario al operar sobre otra."""
        first, other = self.session(), self.session()
        self.assertNotEqual(first["id"], other["id"])
        self.valid_scan(self.scan(first["id"]), "registered")
        self.assertEqual(self.snapshot(other["id"]), other)

    def test_historial_de_la_carga_inicial(self):
        """Cada bulto precargado tiene su propia lectura y el historial termina con la apertura."""
        initial = self.session()
        events = initial["events"]
        self.assertEqual(len(events), 11)
        self.assertEqual(events[-1]["kind"], "opened")
        scans = [ev for ev in events if ev["kind"] == "scan"]
        self.assertCountEqual([ev["code"] for ev in scans], [f"MD-{i:03}" for i in range(1, 11)])
        parcels = {p["code"]: p for p in initial["parcels"]}
        for ev in scans:
            self.assertEqual(self.check_time(ev["at"]), self.check_time(parcels[ev["code"]]["at"]))
        timestamps = [self.check_time(ev["at"]) for ev in events]
        self.assertEqual(timestamps, sorted(timestamps, reverse=True))

    def test_alta_e_historial(self):
        """Una lectura actualiza el contador, el bulto y el historial persistidos."""
        first = self.session()
        snap = self.valid_scan(self.scan(first["id"]), "registered")
        self.assertEqual(snap, self.snapshot(first["id"]))
        self.assertEqual(snap["received"], 11)
        self.assertEqual(snap["parcels"][10]["condition"], "ok")
        self.assertEqual(len(snap["events"]), len(first["events"]) + 1)
        event = snap["events"][0]
        self.assertEqual((event["kind"], event["code"]), ("scan", "MD-011"))
        self.check_time(event["at"])

    def test_reintento(self):
        """Un reenvío devuelve el mismo estado completo, incluidos eventos y fecha."""
        key = self.session()["id"]
        first = self.valid_scan(self.scan(key), "registered")
        again = self.valid_scan(self.scan(key), "duplicate")
        self.assertEqual(again, first)
        self.assertEqual(self.snapshot(key), first)

    def test_dano(self):
        """Una incidencia queda asociada al bulto y al cómputo de daños."""
        key = self.session()["id"]
        snap = self.valid_scan(self.scan(key, condition="damaged", note="Caja mojada"), "registered")
        self.assertEqual((snap["received"], snap["damaged"]), (11, 1))
        parcel = snap["parcels"][10]
        self.assertEqual((parcel["condition"], parcel["note"]), ("damaged", "Caja mojada"))
        self.assertEqual(self.snapshot(key), snap)

    def test_reintento_con_otros_datos(self):
        """Cambiar las condiciones de una lectura previa da conflicto y conserva su contenido."""
        key = self.session()["id"]
        accepted = self.valid_scan(self.scan(key, condition="damaged", note="Mojada"), "registered")
        self.expect_error(self.scan(key, condition="damaged", note="Abierta"), 409)
        self.expect_error(self.scan(key, condition="ok"), 409)
        self.assertEqual(self.snapshot(key), accepted)

    def test_datos_invalidos(self):
        """Rechazo de etiquetas desconocidas, condiciones inválidas y daños sin nota válida."""
        initial = self.session()
        fields = [
            {"code": "MD-013", "condition": "ok"},
            {"code": "MD-011", "condition": "otro"},
            {"code": "MD-011", "condition": "damaged"},
            {"code": "MD-011", "condition": "damaged", "note": "   "},
            {"code": "MD-011", "condition": "damaged", "note": "a" * 161},
        ]
        for body in fields:
            with self.subTest(body=body):
                self.expect_error(self.api.call("POST", f"/sessions/{initial['id']}/scans", body), 400)
        self.assertEqual(self.snapshot(initial["id"]), initial)

    def test_trim_y_limite(self):
        """Los 160 caracteres permitidos se cuentan tras quitar espacios exteriores."""
        key = self.session()["id"]
        note = "a" * 160
        snap = self.valid_scan(self.scan(key, condition="damaged", note=f"  {note}  "), "registered")
        self.assertEqual(snap["parcels"][10]["note"], note)

    def test_incompleta_sin_justificacion(self):
        """Una recepción incompleta requiere justificación para cerrar."""
        initial = self.session()
        self.expect_error(self.close(initial["id"], "  "), 409)
        self.assertEqual(self.snapshot(initial["id"]), initial)

    def test_cierre_parcial(self):
        """Cierre justificado, reintento de cierre y bloqueo de altas posteriores."""
        key = self.session()["id"]
        self.assertEqual(self.close(key, "Faltan dos cajas")[0], 200)
        closed = self.snapshot(key)
        self.assertIs(closed["closed"], True)
        self.assertEqual(closed["closeNote"], "Faltan dos cajas")
        self.assertEqual(closed["events"][0]["kind"], "close")
        self.assertEqual(self.close(key, "Faltan dos cajas")[0], 200)
        self.expect_error(self.scan(key), 409)
        self.assertEqual(self.snapshot(key), closed)

    def test_cierre_completo(self):
        """Tras recibir doce bultos se puede cerrar y volver a confirmar la lectura original."""
        key = self.session()["id"]
        self.valid_scan(self.scan(key), "registered")
        self.valid_scan(self.scan(key, code="MD-012"), "registered")
        self.assertEqual(self.close(key)[0], 200)
        closed = self.snapshot(key)
        self.assertEqual((closed["closed"], closed["received"]), (True, 12))
        self.assertEqual(self.valid_scan(self.scan(key), "duplicate"), closed)

    def test_lecturas_simultaneas(self):
        """Ocho terminales simultáneos producen una lectura y siete confirmaciones de duplicado."""
        initial = self.session()
        clients = 8
        start = threading.Barrier(clients)

        def send(_):
            start.wait(timeout=15)
            return self.scan(initial["id"])

        with ThreadPoolExecutor(max_workers=clients) as workers:
            responses = list(workers.map(send, range(clients)))
        self.assertEqual([status for status, _ in responses], [200] * clients)
        outcomes = Counter(body["outcome"] for _, body in responses)
        self.assertEqual(outcomes, {"registered": 1, "duplicate": clients - 1})
        final = self.snapshot(initial["id"])
        self.assertEqual(final["received"], 11)
        self.assertEqual(len(final["events"]), len(initial["events"]) + 1)

    def test_sesion_inexistente(self):
        """Lectura, escaneo y cierre informan de una sesión inexistente."""
        key = str(uuid4())
        self.expect_error(self.api.call("GET", f"/sessions/{key}"), 404)
        self.expect_error(self.scan(key), 404)
        self.expect_error(self.close(key, "Prueba"), 404)


class Resultados(unittest.TextTestResult):
    def __init__(self, *args, **kwargs):
        super().__init__(*args, **kwargs)
        self.cases = []

    def startTest(self, test):
        self.started = time.perf_counter()
        super().startTest(test)

    def stopTest(self, test):
        failed = any(t == test or getattr(t, "test_case", None) == test for t, _ in self.failures + self.errors)
        self.cases.append({"name": test._testMethodName, "criterion": test.shortDescription(),
                           "passed": not failed, "ms": round((time.perf_counter() - self.started) * 1000)})
        super().stopTest(test)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, help="Origen del servicio, sin /api")
    parser.add_argument("--json", type=Path, help="Informe local de la ejecución")
    options = parser.parse_args()
    Recepcion.api = API(options.base)
    suite = unittest.defaultTestLoader.loadTestsFromTestCase(Recepcion)
    result = unittest.TextTestRunner(verbosity=2, resultclass=Resultados).run(suite)
    if options.json:
        evidence = {"utc": datetime.now(timezone.utc).isoformat(), "base": options.base,
                    "passed": result.wasSuccessful(), "cases": result.cases}
        options.json.write_text(json.dumps(evidence, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    sys.exit(0 if result.wasSuccessful() else 1)
