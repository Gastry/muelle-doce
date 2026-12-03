"""Export a standalone PDF with results from both live concurrency experiments."""
import argparse
from pathlib import Path
from playwright.sync_api import expect, sync_playwright

parser = argparse.ArgumentParser()
parser.add_argument("--base", default="https://muelle-doce.gastry.es")
args = parser.parse_args()
target = Path(__file__).resolve().parents[1] / "presentacion/muelle-doce.pdf"
with sync_playwright() as pw:
    browser = pw.chromium.launch()
    page = browser.new_page(viewport={"width":1280, "height":720}, reduced_motion="reduce")
    page.goto(args.base.rstrip("/") + "/presentacion/#supervisores")
    page.locator("#race-shift").click()
    expect(page.locator("#shift-result")).to_contain_text("Verificado", timeout=25000)
    page.goto(args.base.rstrip("/") + "/presentacion/#concurrencia")
    page.locator("#run").click()
    expect(page.locator("#runstate")).to_contain_text("Verificado", timeout=25000)
    page.evaluate("""() => {
      document.title = 'Muelle Doce · Centro de operaciones y recepción de mercancías';
      for (const a of document.querySelectorAll('a[href]')) {
        const url = new URL(a.href);
        if (url.origin === location.origin)
          a.href = 'https://muelle-doce.gastry.es' + url.pathname + url.search + url.hash;
      }
      const slides = Array.from(document.querySelectorAll('main section'));
      slides.forEach((s,i) => {
        const footer = document.createElement('div');
        footer.className = 'printline';
        const link = document.createElement('a');
        link.textContent = 'Muelle Doce · Abrir esta diapositiva interactiva';
        link.href = 'https://muelle-doce.gastry.es/presentacion/#' + s.id;
        const n = document.createElement('span');
        n.textContent = (i+1) + ' / ' + slides.length;
        footer.append(link,n); s.append(footer);
      });
    }""")
    page.add_style_tag(content="""@media print {
      .slide {position:relative;padding-bottom:0.72in}
      .printline {position:absolute;bottom:.22in;left:.48in;right:.48in;border-top:1px solid #b6c1af;
        display:flex;justify-content:space-between;padding-top:5px;font:10pt system-ui;color:#49594c}
      .copy > a, .terminal a {display:inline-block}
      .proof-camera img {max-height:4.7in}
    }""")
    page.pdf(path=str(target), print_background=True, prefer_css_page_size=True, tagged=True)
    browser.close()
