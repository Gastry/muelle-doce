"""Recorrido visual de dos navegadores con una cámara virtual de Chromium y etiquetas QR reales."""
import argparse
from datetime import datetime, timezone
import json
from pathlib import Path
import re
import tempfile
import time
from urllib.parse import parse_qs, urlparse

import cv2
import numpy as np
from playwright.sync_api import expect, sync_playwright


def decode_image(png):
    pixels = cv2.imdecode(np.frombuffer(png, np.uint8), cv2.IMREAD_GRAYSCALE)
    padded = cv2.copyMakeBorder(pixels, 40, 40, 40, 40, cv2.BORDER_CONSTANT, value=255)
    value, _, _ = cv2.QRCodeDetector().detectAndDecode(padded)
    if not value:
        raise AssertionError("El QR visible en el navegador no se pudo decodificar")
    return value


def camera_fixture(path, qr_png):
    """Convierte la imagen emitida por supervisión en fotogramas de una webcam virtual."""
    qr = cv2.imdecode(np.frombuffer(qr_png, np.uint8), cv2.IMREAD_GRAYSCALE)
    scaled = cv2.resize(qr, (310, 310), interpolation=cv2.INTER_NEAREST)
    height, width = 480, 640
    frame = np.full((height, width), 235, dtype=np.uint8)
    top = (height - scaled.shape[0]) // 2
    left = (width - scaled.shape[1]) // 2
    frame[top:top + scaled.shape[0], left:left + scaled.shape[1]] = 16 + scaled.astype(float) * (219 / 255)
    chroma = bytes([128]) * (width * height // 2)
    with path.open("wb") as stream:
        stream.write(b"YUV4MPEG2 W640 H480 F10:1 Ip A1:1 C420\n")
        for _ in range(4):
            stream.write(b"FRAME\n" + frame.tobytes() + chroma)


def run(base, camera, screenshots, check_webkit, check_presentation):
    results = []

    def verified(name):
        results.append(name)
        print(f"OK  {name}", flush=True)

    def photo(page, name):
        if screenshots:
            screenshots.mkdir(parents=True, exist_ok=True)
            page.screenshot(path=str(screenshots / name), animations="disabled")

    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        desktop = browser.new_context(viewport={"width": 1440, "height": 900}, reduced_motion="reduce")
        supervisor = desktop.new_page()
        errors = []
        supervisor.on("pageerror", lambda exc: errors.append(str(exc)))
        supervisor.goto(base, wait_until="domcontentloaded")
        count = supervisor.get_by_test_id("received-count")
        expect(count).to_have_text("10", timeout=45000)
        verified("Sesión nueva visible con 10 bultos")
        photo(supervisor, "supervision.png")

        search = supervisor.get_by_role("searchbox", name="Buscar por código de bulto")
        status_filter = supervisor.get_by_role("combobox", name="Estado", exact=True)
        status_filter.select_option("ok")
        search.fill("MD-001")
        expect(supervisor.locator("tbody tr")).to_have_count(1)
        supervisor.get_by_role("button", name="Detalle de MD-001").click()
        expect(supervisor.get_by_role("dialog")).to_contain_text("MD-001")
        supervisor.keyboard.press("Escape")
        search.fill("")
        status_filter.select_option("pending")
        expect(supervisor.locator("tbody tr")).to_have_count(2)
        verified("Filtro por estado, búsqueda y detalle del manifiesto")

        supervisor.get_by_test_id("label-open").first.click()
        label = supervisor.get_by_test_id("label-qr").first
        expect(label).to_be_visible()
        pixels = label.screenshot()
        payload = decode_image(pixels)
        assert payload == "MD-011", payload
        camera_fixture(camera, pixels)
        verified("El QR impreso en pantalla se decodifica como MD-011")
        supervisor.keyboard.press("Escape")

        supervisor.get_by_test_id("pair-open").first.click()
        pair = supervisor.get_by_test_id("pair-qr")
        expect(pair).to_be_visible()
        mobile_url = decode_image(pair.screenshot())
        parsed = urlparse(mobile_url)
        assert parsed.netloc == urlparse(base).netloc, parsed.netloc
        query = parse_qs(parsed.query)
        assert query["view"] == ["operario"] and query["session"][0], query
        key = query["session"][0]
        verified("QR de emparejamiento válido con la sesión exclusiva")
        supervisor.keyboard.press("Escape")

        handset = pw.chromium.launch(args=[
            "--use-fake-device-for-media-stream", "--use-fake-ui-for-media-stream",
            f"--use-file-for-fake-video-capture={camera}",
        ])
        mobile = handset.new_context(viewport={"width": 390, "height": 844}, is_mobile=True,
                                     has_touch=True, permissions=["camera"], reduced_motion="reduce")
        terminal = mobile.new_page()
        terminal.on("pageerror", lambda exc: errors.append(str(exc)))
        terminal.goto(mobile_url, wait_until="domcontentloaded")
        manual = terminal.get_by_test_id("manual-code")
        expect(manual).to_be_visible()
        expect(manual).to_have_value("")
        assert terminal.evaluate("document.documentElement.scrollWidth <= innerWidth")
        photo(terminal, "terminal-movil.png")

        terminal.get_by_test_id("camera-start").click()
        expect(manual).to_have_value("MD-011", timeout=20000)
        verified("El lector web reconoce MD-011 desde getUserMedia en Chromium")
        submit = terminal.get_by_test_id("submit-scan")
        feedback = terminal.get_by_test_id("scan-feedback")
        submit.click()
        expect(count).to_have_text("11", timeout=15000)
        expect(feedback).to_be_visible()
        verified("El escaneo de un segundo navegador se refleja en supervisión")

        def snap():
            response = desktop.request.get(f"{base}/api/sessions/{key}")
            assert response.ok
            return response.json()

        before = snap()
        submit.click()
        expect(feedback).to_contain_text(re.compile("ya|duplicad|repetid", re.I))
        assert snap() == before
        verified("Duplicado reconocido con inventario e historial intactos")

        manual.fill("MD-012")
        terminal.get_by_test_id("condition-damaged").click()
        submit.click()
        expect(terminal.get_by_role("alert")).to_contain_text(re.compile("daño", re.I))
        assert snap() == before
        terminal.get_by_test_id("damage-note").fill("Esquina golpeada")
        submit.click()
        expect(count).to_have_text("12", timeout=15000)
        state = snap()
        assert (state["damaged"], state["parcels"][-1]["note"]) == (1, "Esquina golpeada")
        verified("Entrada manual de bulto dañado y nota persistida")

        supervisor.get_by_test_id("history-open").first.click()
        history = supervisor.get_by_role("dialog")
        expect(history.get_by_text(re.compile("MD-012")).first).to_be_visible()
        supervisor.keyboard.press("Escape")
        supervisor.get_by_test_id("close-reception").first.click()
        supervisor.get_by_test_id("confirm-close").click()
        deadline = time.monotonic() + 10
        while not snap()["closed"] and time.monotonic() < deadline:
            time.sleep(.15)
        assert snap()["closed"]
        verified("Cierre en escritorio persistido para la sesión compartida")
        if check_presentation:
            supervisor.goto(base + "/presentacion/#concurrencia", wait_until="domcontentloaded")
            supervisor.get_by_role("button", name="Lanzar 20 lecturas").click()
            expect(supervisor.locator("#news")).to_have_text("1")
            expect(supervisor.locator("#dupes")).to_have_text("19")
            expect(supervisor.locator("#events")).to_have_text("1")
            photo(supervisor, "presentacion-concurrencia.png")
            verified("La presentación ejecuta veinte lecturas y muestra un solo evento")
        assert not errors, errors
        handset.close()
        browser.close()

        if check_webkit:
            webkit = pw.webkit.launch()
            tablet = webkit.new_context(viewport={"width": 820, "height": 1180},
                                        is_mobile=True, has_touch=True, reduced_motion="reduce")
            seed = tablet.request.post(base + "/api/sessions")
            assert seed.status == 201
            sid = seed.json()["id"]
            web = tablet.new_page()
            web.goto(f"{base}/?session={sid}&view=operario", wait_until="domcontentloaded")
            web.get_by_test_id("manual-code").fill("MD-011")
            web.get_by_test_id("submit-scan").click()
            expect(web.get_by_test_id("scan-feedback")).to_contain_text("MD-011")
            assert tablet.request.get(base + "/api/sessions/" + sid).json()["received"] == 11
            assert web.evaluate("document.documentElement.scrollWidth <= innerWidth")
            photo(web, "terminal-tablet-webkit.png")
            verified("WebKit a tamaño tablet registra un bulto mediante el teclado")
            webkit.close()
    return results


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", required=True, help="Origen HTTPS o localhost con la web y API")
    parser.add_argument("--screenshots", type=Path, help="Destino opcional de capturas sintéticas")
    parser.add_argument("--json", type=Path, help="Informe local de la ejecución")
    parser.add_argument("--webkit", action="store_true", help="Añade el recorrido manual con WebKit a tamaño tablet")
    parser.add_argument("--presentacion", action="store_true", help="Ejecuta el experimento real de la presentación")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory() as temp:
        camera = Path(temp) / "etiqueta.y4m"
        checks = run(args.base.rstrip("/"), camera, args.screenshots, args.webkit, args.presentacion)
    if args.json:
        report = {"utc": datetime.now(timezone.utc).isoformat(), "base": args.base,
                  "browser": "Chromium con cámara virtual", "webkit": args.webkit, "passed": True, "checks": checks}
        args.json.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
