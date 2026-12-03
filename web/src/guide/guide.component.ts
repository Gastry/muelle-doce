import { Component, inject, output, signal } from '@angular/core'
import { ReceptionService } from '../session'

@Component({
  selector: 'dock-guide',
  templateUrl: './guide.html',
  styleUrl: './guide.css',
})
export class GuideComponent {
  readonly linkTerminal = output<string | undefined>()
  private readonly api = inject(ReceptionService)
  readonly pending = signal(false)
  readonly error = signal('')
  readonly result = signal<Awaited<ReturnType<ReceptionService['tryDoubleScan']>> | null>(null)

  async run() {
    if (this.pending()) return
    this.pending.set(true)
    this.error.set('')
    this.result.set(null)
    try {
      this.result.set(await this.api.tryDoubleScan('MD-011'))
    } catch (e) {
      this.error.set(e instanceof Error ? e.message : 'La prueba no pudo completarse. Puedes repetirla.')
    } finally {
      this.pending.set(false)
    }
  }
}
