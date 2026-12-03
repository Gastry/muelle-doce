import {
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  ViewChild,
  computed,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core'
import { FormsModule } from '@angular/forms'
import { ApiError, ReceptionService } from '../session'
import { QrComponent } from '../qr.component'
import { Decision, Dock, Load, Preview, Shift, ShiftApi, Strategy, Version, hour } from './shift-api'

@Component({
  selector: 'dock-shift',
  imports: [FormsModule, QrComponent],
  templateUrl: './shift.html',
  styleUrl: './shift.css',
})
export class ShiftComponent implements OnInit, OnDestroy {
  sessionId = input.required<string>()
  openReception = output<void>()
  @ViewChild('shareDialog', { static: true }) private shareDialog!: ElementRef<HTMLDialogElement>
  @ViewChild('simulator') private simulator?: ElementRef<HTMLElement>
  apiState = inject(ReceptionService)
  readonly hour = hour
  readonly docks: Dock[] = ['A', 'B', 'C']
  readonly delays = [15, 30, 45, 60]
  readonly current = signal<Version<Shift> | null>(null)
  readonly draft = signal<Version<Preview> | null>(null)
  readonly delay = signal(30)
  readonly strategy = signal<Strategy>('balance')
  readonly chartMode = signal<'current' | 'proposed'>('current')
  readonly selected = signal('REC-042')
  readonly reason = signal('')
  readonly busy = signal(false)
  readonly sharing = signal(false)
  readonly copied = signal(false)
  readonly status = signal('')
  readonly danger = signal(false)
  readonly networkError = signal('')
  readonly conflict = signal(false)
  readonly strategies: Record<Strategy, string> = { keep: 'Mantener muelles', balance: 'Equilibrar carga' }
  readonly chosenPlan = computed(() => this.draft()?.value.plans.find((p) => p.strategy === this.strategy()))
  readonly base = signal<Shift | null>(null)
  readonly stale = computed(
    () => !!this.draft() && this.draft()?.value.revision !== this.current()?.value.revision,
  )
  readonly visibleLoads = computed(() =>
    this.chartMode() === 'proposed' && this.chosenPlan()
      ? this.chosenPlan()!.loads
      : this.current()?.value.loads || [],
  )
  readonly horizon = computed(() =>
    Math.max(
      180,
      30 *
        Math.ceil(
          Math.max(
            0,
            ...(this.current()?.value.loads || []).map((l) => l.end),
            ...(this.draft()?.value.plans.flatMap((p) => p.loads) || []).map((l) => l.end),
          ) / 30,
        ),
    ),
  )
  readonly tickStep = computed(() => (this.horizon() > 240 ? 60 : 30))
  readonly ticks = computed(() =>
    Array.from({ length: Math.floor(this.horizon() / this.tickStep()) + 1 }, (_, i) => i * this.tickStep()),
  )
  readonly detail = computed(() => this.visibleLoads().find((l) => l.ref === this.selected()))
  readonly changes = computed(() => {
    const plan = this.chosenPlan(),
      base = this.base()
    if (!plan || !base) return []
    return plan.loads.flatMap((load) => {
      const old = base.loads.find((l) => l.ref === load.ref)
      return old && this.differs(old, load) ? [{ before: old, after: load }] : []
    })
  })
  readonly shareUrl = computed(() => {
    const url = new URL('/', location.origin)
    url.searchParams.set('session', this.sessionId())
    url.searchParams.set('view', 'turno')
    return url.href
  })
  private service!: ShiftApi
  private timer = 0
  private active = true
  private syncing = false
  private stamp = new Intl.DateTimeFormat('es-ES', { dateStyle: 'short', timeStyle: 'short' })
  constructor() {
    effect(() => {
      this.apiState.invalidation()
      untracked(() => {
        if (this.service) void this.refresh()
      })
    })
  }
  ngOnInit() {
    this.service = new ShiftApi(this.sessionId())
    void this.refresh()
    this.timer = window.setInterval(() => {
      if (!document.hidden) void this.refresh()
    }, 3000)
  }
  ngOnDestroy() {
    this.active = false
    window.clearInterval(this.timer)
  }
  private apply(version: Version<Shift>) {
    if (this.active && (!this.current() || version.value.revision > this.current()!.value.revision))
      this.current.set(version)
  }
  async refresh() {
    if (this.syncing || !this.active) return
    this.syncing = true
    try {
      const value = await this.service.read()
      this.apply(value)
      if (this.active) this.networkError.set('')
    } catch (e) {
      if (this.active) this.networkError.set(this.message(e))
    } finally {
      this.syncing = false
    }
  }
  private message(e: unknown) {
    return e instanceof Error ? e.message : 'La operación no pudo completarse.'
  }
  private differs(a: Load, b: Load) {
    return a.start !== b.start || a.end !== b.end || a.dock !== b.dock
  }
  lane(dock: Dock) {
    return this.docks.indexOf(dock)
  }
  isChanged(load: Load) {
    return this.chartMode() === 'proposed' && this.changes().some((c) => c.after.ref === load.ref)
  }
  when(event: Decision) {
    return this.stamp.format(new Date(event.at))
  }
  setDelay(value: number) {
    this.delay.set(value)
    this.draft.set(null)
    this.base.set(null)
    this.chartMode.set('current')
    this.conflict.set(false)
    this.status.set('')
    this.danger.set(false)
  }
  async simulate() {
    if (this.busy()) return
    this.busy.set(true)
    this.status.set('')
    this.danger.set(false)
    try {
      let source = this.current()
      const candidate = await this.service.preview(this.delay())
      if (!source || source.value.revision !== candidate.value.revision) source = await this.service.read()
      if (!this.active) return
      this.apply(source)
      if (source.value.revision !== candidate.value.revision)
        throw new Error('El turno cambió mientras se calculaba la alternativa. Vuelve a simular.')
      this.base.set(source.value)
      this.draft.set(candidate)
      this.chartMode.set('proposed')
      this.conflict.set(false)
      this.status.set('Simulación calculada sobre la revisión ' + candidate.value.revision + '.')
    } catch (e) {
      if (this.active) {
        this.danger.set(true)
        this.status.set(this.message(e))
      }
    } finally {
      if (this.active) this.busy.set(false)
    }
  }
  selectStrategy(which: Strategy) {
    this.strategy.set(which)
    this.chartMode.set('proposed')
  }
  async confirm() {
    const preview = this.draft(),
      reason = this.reason().trim()
    if (!preview || this.busy()) return
    this.status.set('')
    this.danger.set(false)
    if (reason.length < 3 || reason.length > 160) {
      this.status.set('Escribe un motivo de entre 3 y 160 caracteres.')
      this.danger.set(true)
      return
    }
    this.busy.set(true)
    try {
      const updated = await this.service.confirm(preview.value.delay, this.strategy(), reason, preview.etag)
      if (!this.active) return
      this.apply(updated)
      this.chartMode.set('current')
      this.draft.set(null)
      this.base.set(null)
      this.reason.set('')
      this.conflict.set(false)
      this.status.set('Decisión confirmada. El turno está en la revisión ' + updated.value.revision + '.')
    } catch (e) {
      if (!this.active) return
      this.danger.set(true)
      if (e instanceof ApiError && e.status === 412) {
        this.conflict.set(true)
        this.status.set(
          'Conflicto de revisión: otra persona confirmó un cambio. Hemos conservado tu motivo y tu propuesta. Vuelve a simular sobre el turno vigente.',
        )
        await this.refresh()
      } else this.status.set(this.message(e))
    } finally {
      if (this.active) this.busy.set(false)
    }
  }
  focusSimulator() {
    this.simulator?.nativeElement.focus({ preventScroll: true })
    this.simulator?.nativeElement.scrollIntoView({
      behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth',
      block: 'start',
    })
  }
  exportHistory() {
    const snapshot = this.current()?.value
    if (!snapshot?.history.length) return
    const columns = [
      'Revisión',
      'Fecha UTC',
      'Decisión',
      'Retraso (min)',
      'Espera (min)',
      'Cambios de muelle',
      'Motivo',
    ]
    const values = snapshot.history.map((event) => [
      event.revision,
      event.at,
      this.strategies[event.strategy],
      event.delay,
      event.waitMinutes,
      event.moved,
      event.reason,
    ])
    const quote = (cell: string | number) => {
      const text = String(cell)
      // Quote the field and explicitly keep spreadsheet formula prefixes as text.
      const safe = /^[\s\u0000-\u001f]*[=+@\-＝＋－＠]/u.test(text) ? "'" + text : text
      return '"' + safe.replaceAll('"', '""') + '"'
    }
    const csv = [columns, ...values].map((row) => row.map(quote).join(';')).join('\r\n')
    const href = URL.createObjectURL(new Blob(['\ufeff', csv], { type: 'text/csv;charset=utf-8' }))
    const download = document.createElement('a')
    download.href = href
    download.download = 'muelle-doce-decisiones-r' + snapshot.revision + '.csv'
    download.click()
    window.setTimeout(() => URL.revokeObjectURL(href), 1000)
  }
  share() {
    this.copied.set(false)
    this.sharing.set(true)
    this.shareDialog.nativeElement.showModal()
  }
  hideShare() {
    this.shareDialog.nativeElement.close()
    this.sharing.set(false)
  }
  async copyShare() {
    try {
      await navigator.clipboard.writeText(this.shareUrl())
      this.copied.set(true)
    } catch {
      const field = this.shareDialog.nativeElement.querySelector('input')
      field?.focus()
      field?.select()
    }
  }
}
