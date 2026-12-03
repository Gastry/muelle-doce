"""Filma un turno de prueba con dos navegadores y respuestas HTTP reales.

python media/render_turno.py http://127.0.0.1:8798
Reutiliza las dependencias de render.py. Cada ejecución abre una sesión independiente.
"""
import argparse
import subprocess
from pathlib import Path

from PIL import Image, ImageDraw
from playwright.sync_api import expect, sync_playwright

from render import FFMPEG, FPS, GREEN, INK, LIME, MUTED, SIZE, WHITE, fit, shot, text


def collect(url):
    images = {}
    with sync_playwright() as pw:
        browser = pw.chromium.launch()
        def console():
            return browser.new_page(viewport={"width":1180,"height":820}, device_scale_factor=1.25, locale="es-ES")
        lead = console()
        lead.goto(url)
        lead.get_by_test_id("shift-open").click()
        expect(lead.get_by_test_id("shift-revision")).to_have_text("1")
        lead.evaluate("document.fonts.ready")
        images["initial"] = shot(lead.locator(".board"))
        other = console()
        other.goto(lead.url)
        expect(other.get_by_test_id("shift-revision")).to_have_text("1")
        for page in [lead, other]:
            page.get_by_test_id("shift-delay").select_option("30")
            with page.expect_response(lambda r:r.url.endswith("/shift/preview")) as response:
                page.get_by_test_id("shift-preview").click()
            payload=response.value.json()
            assert response.value.status == 200 and payload["delay"]==30
            assert [(p["strategy"],p["waitMinutes"],p["moved"]) for p in payload["plans"]]==[("keep",60,0),("balance",0,1)]
        for name in ("keep","balance"):
            lead.get_by_test_id("shift-"+name).click()
            images[name] = shot(lead.get_by_test_id("shift-"+name))
            images[name+"Board"] = shot(lead.locator(".board"))
        reason="Liberar el muelle A y conservar la llegada de REC-043."
        lead.get_by_test_id("shift-reason").fill(reason)
        with lead.expect_response(lambda r:r.url.endswith("/shift/decisions")) as committed:
            lead.get_by_test_id("shift-confirm").click()
        response=committed.value
        assert response.status == 200 and response.headers["etag"]=='"2"'
        assert response.request.all_headers()["if-match"]=='"1"'
        expect(lead.get_by_test_id("shift-revision")).to_have_text("2")
        images["saved"] = shot(lead.get_by_test_id("shift-history").locator("li").first)

        other.get_by_test_id("shift-reason").fill("Mantener el plan de mi borrador.")
        with other.expect_response(lambda r:r.url.endswith("/shift/decisions")) as stale:
            other.get_by_test_id("shift-confirm").click()
        assert stale.value.status==412 and stale.value.json()["status"]==412
        assert stale.value.request.all_headers()["if-match"]=='"1"'
        expect(other.get_by_test_id("shift-feedback")).to_contain_text("Conflicto")
        images["conflict"] = shot(other.get_by_test_id("shift-feedback"))
        lead.reload()
        expect(lead.get_by_test_id("shift-history")).to_contain_text(reason)
        assert lead.get_by_test_id("shift-history").locator("li").count()==1
        images["after"] = shot(lead.locator(".board"))
        images["engine"] = shot(lead.locator(".engine"))
        browser.close()
    return images


def slide(stage, heading, caption):
    im=Image.new("RGB",SIZE,GREEN)
    d=ImageDraw.Draw(im)
    text(d,(48,30),"Muelle Doce.",29,WHITE,True)
    text(d,(838,36),"PLANIFICACIÓN DEL TURNO",23,MUTED,mono=True)
    d.line((48,79,1232,79),fill="#536a58")
    text(d,(49,103),stage,19,LIME,mono=True)
    text(d,(45,143),heading,48,WHITE,True)
    d.line((48,560,1232,560),fill="#536a58")
    for i, line in enumerate(caption.split("\n")):
        text(d,(48,583+i*40),line,28)
    return im


def cards(images):
    slides=[]
    im=slide("AGENDA  /  REVISIÓN 1","Un retraso afecta a todo el turno.",
        "REC-042 ocupa el muelle A. Si su descarga se prolonga media hora,\n¿qué hacemos con los dos camiones que vienen detrás?")
    fit(im,images["initial"],(45,228,1190,310))
    slides.append((6,im))

    im=slide("SIMULACIÓN  /  +30 MIN","Dos decisiones, dos resultados.",
        "En la misma revisión, mantener el muelle retrasa dos citas. Repartir la carga\naprovecha un hueco libre y conserva las horas de llegada.")
    for x, name, value in [(48,"keep","60 min"),(653,"balance","0 min")]:
        d=ImageDraw.Draw(im)
        d.rounded_rectangle((x,230,x+572,525),radius=10,fill="#e8eedb" if name=="keep" else LIME)
        text(d,(x+25,251),value,65,INK,True)
        text(d,(x+29,341),"de espera acumulada",21,"#40533a")
        fit(im,images[name],(x+32,385,510,109))
    slides.append((8,im))

    for variant, title, caption in [
        ("keep","Mantener las citas en A.","REC-043 y REC-044 se retrasan media hora cada una.\nEl muelle C mantiene sus dos citas de frío."),
        ("balance","Mover una carga a B.","REC-043 entra en el muelle B a las 09:00 y REC-044 conserva su hora.\nLa simulación todavía no cambia el plan vigente.")]:
        im=slide("SIMULACIÓN  /  +30 MIN",title,caption)
        fit(im,images[variant+"Board"],(45,228,1190,310))
        slides.append((5,im))

    im=slide("CONFIRMACIÓN  /  REVISIÓN 2","Una decisión queda registrada.",
        "La API comprueba la revisión, recalcula el plan y guarda el motivo con su efecto.\nLos demás supervisores pueden consultar la decisión.")
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((50,242,512,514),radius=12,fill=INK,outline="#526e59",width=2)
    text(d,(76,275),'If-Match  "1"',28,MUTED,mono=True)
    text(d,(75,333),"HTTP 200",51,LIME,True)
    text(d,(76,433),'ETag      "2"',28,MUTED,mono=True)
    fit(im,images["saved"],(549,245,681,266),"#f2f4e9")
    slides.append((7,im))

    im=slide("OTRO NAVEGADOR  /  REVISIÓN 1","El borrador antiguo recibe un 412.",
        "El segundo supervisor intenta confirmar su copia. La API detecta el conflicto\ny la web conserva el motivo para que pueda volver a simular.")
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((50,242,512,514),radius=12,fill=INK,outline="#526e59",width=2)
    text(d,(76,275),'If-Match  "1"',28,MUTED,mono=True)
    text(d,(75,333),"HTTP 412",51,"#ffb098",True)
    text(d,(76,433),"Revisión vigente  2",23,MUTED,mono=True)
    fit(im,images["conflict"],(550,268,680,200),"#f9e3da")
    slides.append((7,im))

    im=slide("RECARGA  /  TURNO CONFIRMADO","El turno conserva una sola decisión.",
        "Al recargar persisten la agenda y el registro. La demo pública muestra\nsu motor activo; el repositorio incluye la API .NET y la versión SQL Server.")
    fit(im,images["after"],(45,229,835,294))
    fit(im,images["engine"],(906,270,321,197),"#e4e9db")
    slides.append((5,im))
    return slides


def export(slides):
    target=Path(__file__).with_name("turno.mp4")
    encoder=subprocess.Popen([FFMPEG,"-hide_banner","-loglevel","error","-y","-f","rawvideo","-pix_fmt","rgb24",
        "-video_size","1280x720","-r",str(FPS),"-i","-","-an","-c:v","libx264","-preset","fast",
        "-crf","19","-pix_fmt","yuv420p","-movflags","+faststart",str(target)],stdin=subprocess.PIPE)
    total=sum(seconds*FPS for seconds,_ in slides)
    t=0
    before=None
    for seconds,still in slides:
        for frame in range(seconds*FPS):
            image=Image.blend(before,still,frame/8) if before is not None and frame<8 else still.copy()
            d=ImageDraw.Draw(image)
            d.line((48,687,1232,687),fill="#49634f",width=3)
            d.line((48,687,48+int(1184*(t+1)/total),687),fill=LIME,width=3)
            encoder.stdin.write(image.tobytes())
            t+=1
        before=still
    encoder.stdin.close()
    if encoder.wait(): raise RuntimeError("Falló la codificación de turno.mp4")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("url")
    export(cards(collect(parser.parse_args().url)))
