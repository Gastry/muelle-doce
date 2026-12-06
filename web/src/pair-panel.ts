import { Component, OnInit, inject, input, signal } from '@angular/core'
import { QrComponent } from './qr.component'
import { ReceptionService } from './session'

@Component({
  selector: 'dock-pair-panel',
  imports: [QrComponent],
  template: `
    <p>Apunta a este QR con la cámara normal del teléfono. Abre el enlace y permite usar la cámara.</p>
    @if (url(); as link) {
      <div class="qr-sheet">
        <dock-qr [value]="link" [nativeSize]="true" description="QR de acceso al terminal de esta recepción" testId="pair-qr"></dock-qr>
      </div>
      <p>Después, vuelve a la etiqueta {{ parcel() }} en esta pantalla y léela con el terminal.</p>
      <div class="dialog-actions">
        <a class="btn outline" [href]="link" target="_blank" rel="noopener">Abrir el terminal en este dispositivo</a>
        <button type="button" class="btn outline" (click)="copy(link)">Copiar enlace</button>
      </div>
      <details>
        <summary>Ver enlace al terminal</summary>
        <input #field id="session-link" class="link-field" aria-label="Enlace al terminal"
          [value]="link" readonly (focus)="field.select()" />
      </details>
    } @else if (error()) {
      <p role="alert">{{ error() }}</p>
      <button type="button" class="btn outline" (click)="load()">Reintentar</button>
    } @else {
      <p role="status">Preparando el enlace. La primera conexión tras una pausa puede tardar un momento.</p>
    }
    @if (notice()) { <p role="status">{{ notice() }}</p> }
  `,
  styles: [`
    :host { display: block; }
    .qr-sheet dock-qr { width: min(250px, 100%); }
    p { margin: 10px 0; color: var(--muted); line-height: 1.45; }
    details { margin-top: 12px; font-size: .86rem; }
    summary { cursor: pointer; }
    input { width: 100%; margin-top: 6px; }
  `],
})
export class PairPanelComponent implements OnInit {
  private readonly api = inject(ReceptionService)
  readonly sessionId = input<string>()
  readonly parcel = input('')
  readonly url = signal('')
  readonly error = signal('')
  readonly notice = signal('')

  ngOnInit() { void this.load() }

  async load() {
    this.error.set('')
    try {
      const id = this.sessionId() ?? await this.api.pairingSampleId()
      const url = new URL('/', location.origin)
      url.search = new URLSearchParams({ view: 'operario', session: id, scan: '1' }).toString()
      this.url.set(url.href)
    } catch {
      this.error.set('No se pudo abrir la recepción. Vuelve a intentar el enlace.')
    }
  }

  async copy(link: string) {
    try {
      await navigator.clipboard.writeText(link)
      this.notice.set('Enlace copiado.')
    } catch {
      this.notice.set('Abre «Ver enlace al terminal» para seleccionarlo y copiarlo.')
    }
  }
}
