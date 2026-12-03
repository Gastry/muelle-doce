"""Reproduce the silent film from a running demo and the two TRX files from CI.

python media/render.py http://127.0.0.1:8789 artifacts/sql
Requires Playwright Chromium, Pillow, numpy, opencv-python and imageio-ffmpeg.
"""
import argparse
import hashlib
import io
import json
import subprocess
import tempfile
import xml.etree.ElementTree as ET
from functools import lru_cache
from pathlib import Path

import cv2
import imageio_ffmpeg
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps
from playwright.sync_api import expect, sync_playwright


FPS = 24
SIZE = (1280, 720)
LIME = "#def284"
MUTED = "#bdcdbb"
WHITE = "#f4f4e9"
GREEN = "#12271f"
INK = "#101d17"
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()
OUTPUT = Path(__file__).with_name("recorrido.mp4")


@lru_cache
def font(size, bold=False, mono=False):
    candidates = ("consola.ttf", "DejaVuSansMono.ttf") if mono else (
        ("segoeuib.ttf", "DejaVuSans-Bold.ttf") if bold else ("segoeui.ttf", "DejaVuSans.ttf"))
    for candidate in candidates:
        try:
            return ImageFont.truetype(candidate, size)
        except OSError:
            continue
    raise RuntimeError("Se necesita Segoe UI o DejaVu Sans.")


def shot(locator):
    return Image.open(io.BytesIO(locator.screenshot(animations="disabled"))).convert("RGB")


def decode(image):
    text, _, _ = cv2.QRCodeDetector().detectAndDecode(np.asarray(image.convert("RGB")))
    if not text:
        raise ValueError("No se pudo leer el QR real del navegador.")
    return text


def camera_fixture(qr, folder):
    still = Image.new("RGB", (640, 480), "white")
    still.paste(qr.resize((320, 320), Image.Resampling.NEAREST), (160, 80))
    still.save(folder / "label.png")
    source = folder / "camera.y4m"
    subprocess.run([FFMPEG, "-y", "-loglevel", "error", "-loop", "1",
        "-i", str(folder / "label.png"), "-t", "1", "-r", "12", "-pix_fmt", "yuv420p",
        "-f", "yuv4mpegpipe", str(source)], check=True)
    return source


def capture(base, folder):
    images = {}
    with sync_playwright() as pw:
        desktop = pw.chromium.launch()
        page = desktop.new_page(viewport={"width":1160,"height":800}, locale="es-ES")
        page.goto(base.rstrip("/") + "/?view=supervision")
        expect(page.get_by_test_id("received-count")).to_have_text("10")
        page.evaluate("document.fonts.ready")
        images["first"] = shot(page.locator(".manifest"))
        page.get_by_test_id("label-open").click()
        page.locator("#select-label").select_option("MD-011")
        expect(page.get_by_test_id("label-qr")).to_be_visible()
        qr = shot(page.get_by_test_id("label-qr"))
        assert decode(qr) == "MD-011"
        images["label"] = shot(page.locator(".paper-label"))
        page.get_by_role("button", name="Enlazar terminal móvil").click()
        pairing = decode(shot(page.get_by_test_id("pair-qr")))
        assert pairing == page.locator("#session-link").input_value()
        page.get_by_role("button", name="Volver a la etiqueta MD-011").click()
        page.get_by_role("button", name="Cerrar diálogo").click()

        source = camera_fixture(qr, folder)
        mobile = pw.chromium.launch(args=["--use-fake-ui-for-media-stream","--use-fake-device-for-media-stream",
            f"--use-file-for-fake-video-capture={source}"])
        phone = mobile.new_page(viewport={"width":390,"height":844}, locale="es-ES", permissions=["camera"])
        phone.goto(pairing)
        phone.evaluate("document.fonts.ready")
        expect(phone.get_by_test_id("manual-code")).to_have_value("MD-011", timeout=15000)
        images["form"] = shot(phone.locator(".scan-form"))
        phone.get_by_test_id("submit-scan").click()
        expect(phone.get_by_test_id("scan-feedback")).to_contain_text("registrado", ignore_case=True)
        images["accepted"] = shot(phone.get_by_test_id("scan-feedback"))
        expect(page.get_by_test_id("received-count")).to_have_text("11", timeout=15000)
        images["next"] = shot(page.locator(".manifest"))
        phone.get_by_test_id("camera-start").click()
        expect(phone.get_by_test_id("manual-code")).to_have_value("MD-011")
        phone.get_by_test_id("submit-scan").click()
        expect(phone.get_by_test_id("scan-feedback")).to_contain_text("ya", ignore_case=True)
        images["retry"] = shot(phone.get_by_test_id("scan-feedback"))
        expect(phone.get_by_test_id("received-count")).to_have_text("11")
        page.get_by_test_id("history-open").click()
        images["history"] = shot(page.locator(".timeline li").first)
        mobile.close()
        desktop.close()
    return images


def evidence(directory):
    history = ET.parse(directory / "historial-inicial.trx")
    failed = history.find(".//{*}UnitTestResult[@outcome='Failed']")
    reason = failed.findtext(".//{*}Message", "").splitlines()
    assert failed.get("testName").endswith("HistorialInicialTrazaCadaBultoRecibido")
    assert reason[-2].strip() == "Expected: 10" and reason[-1].strip() == "Actual:   0"
    final = ET.parse(directory / "recepcion.trx")
    tests = final.findall(".//{*}UnitTestResult")
    passed = [r for r in tests if r.get("outcome") == "Passed"]
    assert any(r.get("testName")==failed.get("testName") for r in passed)
    for name in ("TwentyConcurrentScansProduceOneMovement", "RegisteredScanNotifiesPairedSupervisorAfterCommit"):
        assert any(r.get("testName").endswith(name) for r in passed)
    return reason[-2:], f"{len(passed)}/{len(tests)}"


def text(draw, xy, words, size, color=WHITE, bold=False, mono=False):
    draw.text(xy, words, font=font(size,bold,mono), fill=color, anchor="lt", spacing=0)


def fit(canvas, image, box, backdrop=None):
    x,y,w,h = box
    if backdrop:
        ImageDraw.Draw(canvas).rounded_rectangle((x,y,x+w,y+h),radius=10,fill=backdrop)
    img = ImageOps.contain(image,(w,h),Image.Resampling.LANCZOS)
    canvas.paste(img, (x+(w-img.width)//2,y+(h-img.height)//2))


def layout(label,title,caption):
    image = Image.new("RGB", SIZE, GREEN)
    d = ImageDraw.Draw(image)
    d.rounded_rectangle((38,27,73,62),radius=6,fill=LIME)
    text(d,(44,35),"12",18,INK,True)
    text(d,(87,31),"Muelle Doce",27,WHITE,True)
    text(d,(894,38),"RECEPCIÓN DE MERCANCÍAS",21,MUTED,mono=True)
    d.line((38,81,1242,81),fill="#4b6252")
    text(d,(48,127),label.upper(),18,LIME,mono=True)
    for idx,line in enumerate(title.split("\n")):
        text(d,(46,207+idx*64),line,56,WHITE,True)
    d.line((38,565,1242,565),fill="#4b6252")
    for idx,line in enumerate(caption.split("\n")):
        text(d,(47,586+idx*36),line,27)
    return image


def scenes(shots, failure, count):
    result = []
    def card(seconds,label,title,caption):
        image=layout(label,title,caption)
        result.append((seconds,image))
        return image,ImageDraw.Draw(image)

    image,d=card(6,"Supervisión","Diez de doce\nbultos.","Una sesión nueva abre el muelle con diez lecturas confirmadas.\nQuedan dos etiquetas pendientes de recepción.")
    fit(image,shots["first"],(433,181,810,260))

    image,d=card(6,"Emparejamiento","Un móvil,\nla misma\nrecepción.","En la web, pulsa «Enlazar terminal móvil» junto a la etiqueta.\nDesde este vídeo, abre el lector con el QR de la izquierda y lee el bulto de la derecha.")
    d.rounded_rectangle((463,156,765,494),radius=12,fill="#f7f8ef")
    text(d,(488,181),"Probar el terminal",22,INK,True)
    # The film can be paused months later. Give each viewer a live terminal
    # instead of sending their phone to the workstation used during recording.
    address = "https://muelle-doce.gastry.es/?view=operario&scan=1"
    modules = cv2.QRCodeEncoder_create().encode(address)
    qr = ImageOps.expand(Image.fromarray(modules), border=4, fill=255)
    qr = qr.resize((qr.width*5, qr.height*5), Image.Resampling.NEAREST)
    assert decode(qr.convert("RGB")) == address
    image.paste(qr, (614-qr.width//2, 344-qr.height//2))
    fit(image,shots["label"],(784,156,439,338),"#f7f8ef")

    image,d=card(6,"Terminal web","Leer\nMD-011.","Una cámara virtual lee la etiqueta real que generó la aplicación.\nEl operario revisa el código antes de confirmar la entrada.")
    fit(image,shots["label"],(465,174,330,312),"#f7f8ef")
    fit(image,shots["form"],(816,155,405,350),"#f7f8ef")

    image,d=card(6,"Alta confirmada","Once de doce\nbultos.","El terminal confirma el registro. El otro navegador recoge el cambio\ny actualiza el plano de carga de la recepción.")
    fit(image,shots["next"],(434,135,810,265))
    fit(image,shots["accepted"],(507,414,660,82),"#e2efd5")

    image,d=card(6,"Reintento","Sigue\nen once.","Otra lectura del mismo QR recupera la confirmación original.\nEl contador y el movimiento del bulto se conservan.")
    fit(image,shots["retry"],(466,170,737,98),"#f2e9cb")
    fit(image,shots["history"],(466,295,737,95),"#f7f8ef")
    fit(image,shots["next"],(466,411,737,105))

    image,d=card(7,"Revisión de agentes","¿Dónde están\nlas diez\nlecturas?","El agente de aceptación encontró diez bultos recibidos sin lecturas\nen el historial inicial de SQL Server. La nueva prueba reprodujo el fallo.")
    d.rounded_rectangle((472,160,1226,476),radius=12,fill=INK,outline="#64746b",width=2)
    text(d,(499,193),"xUnit  /  regresión histórica",23,"#f4b39b",mono=True)
    text(d,(499,245),"HistorialInicialTrazaCadaBultoRecibido",25,WHITE,mono=True)
    d.line((499,293,1197,293),fill="#485b4d")
    text(d,(499,320),failure[0],31,LIME,mono=True)
    text(d,(499,366),failure[1],31,"#ffa793",mono=True)
    text(d,(499,426),"Assert.Equal(10, scans.Length);",22,MUTED,mono=True)

    image,d=card(6,"Verificación continua","La corrección\nqueda\ncubierta.","La suite pasa contra el motor real de SQL Server. GitHub conserva\nel código, el resultado final y la ejecución del fallo histórico.")
    d.rounded_rectangle((472,160,1226,476),radius=12,fill="#dff394")
    text(d,(501,192),"GITHUB ACTIONS   /   xUnit",23,"#30472d",mono=True)
    text(d,(501,250),count,96,INK,True)
    text(d,(505,390),"pruebas superadas",34,"#243e2a",True)
    d.line((840,242,840,416), fill="#a2bc67", width=2)
    for i, label in enumerate(("Historial inicial", "20 lecturas simultáneas", "Aviso SignalR")):
        text(d,(865,256+i*55),"+",25,"#41602a",mono=True)
        text(d,(899,256+i*55),label,22,INK,True)
    return result


def render(sequence):
    frames = sum(seconds*FPS for seconds,_ in sequence)
    encoder=subprocess.Popen([FFMPEG,"-hide_banner","-loglevel","error","-y","-f","rawvideo","-pix_fmt","rgb24",
        "-video_size","1280x720","-r",str(FPS),"-i","-","-an","-c:v","libx264","-preset","fast",
        "-crf","20","-pix_fmt","yuv420p","-movflags","+faststart",str(OUTPUT)],stdin=subprocess.PIPE)
    total=0
    last=None
    for scene,(seconds,still) in enumerate(sequence):
        for i in range(seconds*FPS):
            image=Image.blend(last,still,i/8) if last is not None and i<8 else still.copy()
            d=ImageDraw.Draw(image)
            if scene == 2 and 8 <= i < 36:
                # Editorial scanning beam over the actual printed parcel label.
                scan_y=279+int(97*(i-8)/28)
                d.line((550,scan_y,709,scan_y),fill="#8bc032",width=3)
            if scene == 5 and 8 <= i < 25:
                d.rectangle((494,361,1110,407),fill=INK)
            if scene == 6 and 8 <= i < 38:
                shown=min(3,(i-8)//10)
                d.rectangle((852,248+shown*55,1212,418),fill="#dff394")
            d.line((38,685,1242,685),fill="#465e4d",width=3)
            d.line((38,685,38+int(1204*(total+1)/frames),685),fill=LIME,width=3)
            encoder.stdin.write(image.tobytes())
            total+=1
        last=still
    encoder.stdin.close()
    if encoder.wait() != 0:
        raise RuntimeError("La exportación de vídeo ha fallado.")


if __name__=="__main__":
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument("url")
    args.add_argument("trx",type=Path)
    target=args.parse_args()
    with tempfile.TemporaryDirectory() as work:
        recorded=capture(target.url,Path(work))
    red,green=evidence(target.trx)
    render(scenes(recorded,red,green))
    # Bind the count shown on the final frame to the distributed MP4.
    provenance = {"shown": green, "sha256": hashlib.sha256(OUTPUT.read_bytes()).hexdigest()}
    OUTPUT.with_suffix(".evidencia.json").write_text(json.dumps(provenance, indent=2) + "\n", encoding="utf-8")
