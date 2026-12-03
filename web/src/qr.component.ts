import { AfterViewInit, Component, ElementRef, OnDestroy, ViewChild, effect, inject, input, output, signal } from '@angular/core'
import { ScanSignals } from './scan-signals'

@Component({
  selector: 'dock-qr',
  template:
    '@if (image()) { <img [src]="image()" [alt]="description()" [attr.data-testid]="testId()" [class.native-size]="nativeSize()" width="220" height="220"> } @else { <span role="status">{{ status() }}</span> }',
  styles: [
    ':host{display:grid;place-items:center;min-height:110px}:host img{display:block;width:100%;height:auto;max-width:245px;image-rendering:pixelated}:host span{font-size:.875rem;color:#4a594d}',
    ':host img.native-size{width:auto;max-width:100%}',
  ],
})
export class QrComponent {
  value = input.required<string>()
  description = input.required<string>()
  testId = input('')
  nativeSize = input(false)
  image = signal('')
  status = signal('Generando QR…')
  constructor() {
    effect((onCleanup) => {
      const content = this.value()
      const size = this.nativeSize() ? { scale: 4 } : { width: 440 }
      let active = true
      this.image.set('')
      this.status.set('Generando QR…')
      import('qrcode')
        .then((module) =>
          module.default.toDataURL(content, {
            ...size,
            margin: 4,
            errorCorrectionLevel: 'M',
            color: { dark: '#15271d', light: '#ffffff' },
          }),
        )
        .then((uri) => {
          if (active) this.image.set(uri)
        })
        .catch(() => {
          if (active) this.status.set('No se pudo generar el QR. Usa el enlace o el código de la etiqueta.')
        })
      onCleanup(() => {
        active = false
      })
    })
  }
}

@Component({
  selector: 'dock-camera',
  template: `
    <video #video muted playsinline aria-label="Vista de la cámara" [hidden]="!active()"></video>
    @if (active()) {
      <button class="btn dark" data-testid="camera-stop" type="button" (click)="stop()">
        Detener cámara
      </button>
    } @else {
      <button
        class="btn lime"
        data-testid="camera-start"
        type="button"
        [disabled]="starting()"
        (click)="start()"
      >
        <span class="scan-icon" aria-hidden="true"></span
        >{{ starting() ? 'Abriendo cámara…' : 'Escanear con la cámara' }}
      </button>
    }
    @if (message()) {
      <p class="camera-note" role="status">{{ message() }}</p>
    }
  `,
  styles: [
    ':host{display:block}video{display:block;width:100%;max-height:300px;object-fit:cover;border-radius:8px;margin-bottom:12px}video[hidden]{display:none}.camera-note{font-size:.88rem;margin:.75rem 0 0;color:#d4dfd4}',
  ],
})
export class CameraComponent implements AfterViewInit, OnDestroy {
  private readonly scanSignals = inject(ScanSignals)
  @ViewChild('video', { static: true }) video!: ElementRef<HTMLVideoElement>
  scanned = output<string>()
  autoStart = input(false)
  active = signal(false)
  starting = signal(false)
  message = signal('')
  private stream?: MediaStream
  private task = 0
  private generation = 0

  ngAfterViewInit() {
    if (this.autoStart()) void this.start()
  }

  async start() {
    this.scanSignals.prepare()
    const epoch = ++this.generation
    this.message.set('')
    this.starting.set(true)
    try {
      if (!navigator.mediaDevices?.getUserMedia)
        throw new Error(
          'La cámara necesita HTTPS y un navegador compatible. Puedes introducir el código de la etiqueta.',
        )
      const decode = (await import('jsqr')).default
      if (epoch !== this.generation) return
      const stream = await navigator.mediaDevices.getUserMedia({
        audio: false,
        video: { facingMode: { ideal: 'environment' } },
      })
      if (epoch !== this.generation) {
        stream.getTracks().forEach((t) => t.stop())
        return
      }
      this.stream = stream
      const video = this.video.nativeElement
      video.srcObject = stream
      this.active.set(true)
      await video.play()
      if (epoch !== this.generation) return
      const canvas = document.createElement('canvas')
      const ctx = canvas.getContext('2d', { willReadFrequently: true })
      if (!ctx) throw new Error('No se pudo leer la imagen de la cámara.')
      const readFrame = () => {
        if (epoch !== this.generation) return
        if (video.readyState >= 2 && video.videoWidth) {
          const factor = Math.min(1, 720 / video.videoWidth)
          canvas.width = Math.round(video.videoWidth * factor)
          canvas.height = Math.round(video.videoHeight * factor)
          ctx.drawImage(video, 0, 0, canvas.width, canvas.height)
          const data = ctx.getImageData(0, 0, canvas.width, canvas.height)
          const found = decode(data.data, data.width, data.height, { inversionAttempts: 'dontInvert' })
          if (found) {
            const code = found.data.trim().toUpperCase()
            if (/^MD-\d{3}$/.test(code)) {
              this.stop()
              this.scanSignals.play('read')
              this.scanned.emit(code)
              return
            }
            this.message.set('Este QR abre una sesión o pertenece a otro sistema. Enfoca una etiqueta MD.')
          }
        }
        this.task = window.setTimeout(readFrame, 140)
      }
      readFrame()
    } catch (error) {
      if (epoch !== this.generation) return
      this.stop()
      this.message.set(
        error instanceof DOMException
          ? 'Cámara no disponible. Revisa los permisos o introduce el código a mano.'
          : error instanceof Error
            ? error.message
            : 'La cámara no está disponible.',
      )
    } finally {
      if (epoch === this.generation) this.starting.set(false)
    }
  }
  stop() {
    this.generation++
    window.clearTimeout(this.task)
    this.stream?.getTracks().forEach((track) => track.stop())
    this.stream = undefined
    this.video.nativeElement.srcObject = null
    this.active.set(false)
    this.starting.set(false)
    this.message.set('')
  }
  ngOnDestroy() {
    this.stop()
  }
}
