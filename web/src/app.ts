import {
  Component,
  ElementRef,
  HostListener,
  OnInit,
  ViewChild,
  computed,
  inject,
  signal,
} from '@angular/core'
import { FormsModule } from '@angular/forms'
import { CameraComponent, QrComponent } from './qr.component'
import { LoadMapComponent } from './load-map.component'
import { ApiError, Condition, DockEvent, Parcel, ReceptionService } from './session'
import { ShiftComponent } from './shift/shift.component'
import { ScanSignals } from './scan-signals'
import { GuideComponent } from './guide/guide.component'
import { PairPanelComponent } from './pair-panel'

type Modal = 'label' | 'gallery' | 'detail' | 'history' | 'close' | 'reset' | null
type View = 'supervision' | 'operario' | 'turno'
type Filter = 'all' | Condition

@Component({
  selector: 'app-root',
  imports: [FormsModule, QrComponent, CameraComponent, LoadMapComponent, ShiftComponent, GuideComponent, PairPanelComponent],
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly scanSignals = inject(ScanSignals)
  readonly api = inject(ReceptionService)
  readonly session = this.api.session
  @ViewChild('dialog') dialog!: ElementRef<HTMLDialogElement>
  @ViewChild('pairDialog') pairDialog!: ElementRef<HTMLDialogElement>
  @ViewChild('parcelInput') parcelInput?: ElementRef<HTMLInputElement>
  readonly view = signal<View>(this.viewFromUrl())
  readonly isGuide = this.isGuideUrl()
  readonly isPairPage = new URLSearchParams(location.search).get('view') === 'enlazar'
  readonly pairing = signal<{ id?: string; parcel?: string } | null>(null)
  readonly scanOnArrival = signal(false)
  readonly modal = signal<Modal>(null)
  readonly loading = signal(true)
  readonly invalidSession = signal(false)
  readonly bootError = signal('')
  readonly busy = signal(false)
  readonly actionError = signal('')
  readonly feedback = signal<{ text: string; tone: 'success' | 'caution' } | null>(null)
  readonly code = signal('')
  readonly condition = signal<'ok' | 'damaged'>('ok')
  readonly note = signal('')
  readonly closeNote = signal('')
  readonly query = signal('')
  readonly filter = signal<Filter>('pending')
  readonly selection = signal('')
  private readonly pendingAtOpen = signal(new Set<string>())
  readonly galleryParcels = computed(() => {
    const parcels = this.session()?.parcels ?? []
    const pending = this.pendingAtOpen()
    return [...parcels.filter(p => pending.has(p.code)), ...parcels.filter(p => !pending.has(p.code))]
  })
  readonly visible = computed(() => {
    const term = this.query().trim().toUpperCase()
    return (
      this.session()?.parcels.filter(
        (p) => (this.filter() === 'all' || this.filter() === p.condition) && p.code.includes(term),
      ) || []
    )
  })
  readonly selected = computed(() => this.session()?.parcels.find((p) => p.code === this.selection()))
  readonly percentage = computed(() => {
    const s = this.session()
    return s?.expected ? Math.round((100 * s.received) / s.expected) : 0
  })
  readonly firstPending = computed(() => {
    const session = this.session()
    return session?.closed ? undefined : session?.parcels.find((p) => p.condition === 'pending')
  })
  readonly firstReceived = computed(() => this.session()?.parcels.find((p) => p.condition === 'ok'))
  readonly labels: Record<Condition, string> = { pending: 'Pendiente', ok: 'Recibido', damaged: 'Dañado' }
  readonly filters: { value: Filter; label: string }[] = [
    { value: 'pending', label: 'Pendientes' },
    { value: 'all', label: 'Todos' },
    { value: 'ok', label: 'Recibidos' },
    { value: 'damaged', label: 'Dañados' },
  ]
  private readonly timeFormat = new Intl.DateTimeFormat('es-ES', {
    hour: '2-digit',
    minute: '2-digit',
    second: '2-digit',
  })
  private bootGeneration = 0

  ngOnInit() {
    if (this.isGuide) void this.api.prepareService().catch(() => {})
    else if (!this.isPairPage) void this.boot()
  }

  private isGuideUrl() {
    const query = new URLSearchParams(location.search)
    return query.get('view') === 'guia' || (!query.has('view') && !query.has('session'))
  }
  private viewFromUrl(): View {
    const requested = new URLSearchParams(location.search).get('view')
    return requested === 'turno' || requested === 'operario' ? requested : 'supervision'
  }
  private stored(): string | null {
    try {
      return sessionStorage.getItem('muelle-doce-session')
    } catch {
      return null
    }
  }
  async boot(fresh = false) {
    const epoch = ++this.bootGeneration
    this.bootError.set('')
    this.invalidSession.set(false)
    this.loading.set(true)
    const incoming = new URLSearchParams(location.search).get('session')
    const id = fresh ? null : incoming || this.stored()
    try {
      const session = await this.api.open(id)
      if (epoch !== this.bootGeneration) return
      try {
        sessionStorage.setItem('muelle-doce-session', session.id)
      } catch {
        /* URL retains the session */
      }
      this.scanOnArrival.set(!fresh && this.view() === 'operario' && new URLSearchParams(location.search).get('scan') === '1')
      this.updateUrl(this.view(), session.id, true)
    } catch (e) {
      if (epoch !== this.bootGeneration) return
      this.invalidSession.set(e instanceof ApiError && e.status === 404)
      this.bootError.set(this.errorText(e))
    } finally {
      if (epoch === this.bootGeneration) this.loading.set(false)
    }
  }
  changeView(view: View) {
    if (this.isGuide) {
      location.assign('/?view=' + view)
      return
    }
    if (this.busy()) return
    this.scanOnArrival.set(false)
    this.dismiss()
    this.view.set(view)
    this.feedback.set(null)
    this.actionError.set('')
    const session = this.session()
    if (session) this.updateUrl(view, session.id, false)
    window.scrollTo({ top: 0, behavior: 'instant' })
  }
  private updateUrl(view: View, id: string, replace: boolean) {
    const url = new URL(location.href)
    url.searchParams.delete('scan')
    url.searchParams.set('session', id)
    if (view !== 'supervision') url.searchParams.set('view', view)
    else url.searchParams.delete('view')
    if (replace) history.replaceState(null, '', url)
    else if (location.href !== url.href) history.pushState(null, '', url)
  }
  @HostListener('window:popstate')
  navigateBack() {
    if (this.isGuide || this.isPairPage) return
    this.scanOnArrival.set(false)
    this.dismiss()
    this.view.set(this.viewFromUrl())
    this.feedback.set(null)
    this.actionError.set('')
    if (new URLSearchParams(location.search).get('session') !== this.session()?.id) void this.boot()
  }
  @HostListener('document:visibilitychange')
  visibility() {
    if (!document.hidden) void this.api.sync()
  }
  show(modal: Exclude<Modal, null>, code?: string) {
    if (modal === 'gallery') {
      this.pendingAtOpen.set(new Set(this.session()?.parcels.filter(p => p.condition === 'pending').map(p => p.code)))
    }
    this.modal.set(modal)
    this.actionError.set('')
    if (modal === 'label' || modal === 'detail') {
      const parcel = this.firstPending() ?? this.firstReceived() ?? this.session()?.parcels[0]
      this.selection.set(code ?? parcel?.code ?? '')
    }
    if (modal === 'close') this.closeNote.set('')
    const dialog = this.dialog.nativeElement
    if (dialog.open) dialog.querySelector<HTMLButtonElement>('.x')?.focus()
    else dialog.showModal()
  }
  dismiss() {
    if (this.dialog?.nativeElement.open) this.dialog.nativeElement.close()
    this.modal.set(null)
    this.actionError.set('')
  }
  closedDialog() {
    if (!this.dialog.nativeElement.open) {
      this.modal.set(null)
      this.actionError.set('')
    }
  }
  cancelDialog(event: Event) {
    if (this.busy()) event.preventDefault()
  }
  openPairing(id?: string, parcel?: string) {
    this.pairing.set({ id, parcel })
    this.pairDialog.nativeElement.showModal()
  }
  time(value: string | null) {
    return value ? this.timeFormat.format(new Date(value)) : '—'
  }
  eventTitle(event: DockEvent) {
    return event.kind === 'close'
      ? 'Recepción cerrada'
      : event.kind === 'opened'
        ? 'Recepción abierta'
        : 'Lectura de ' + event.code
  }
  useCode(code: string) {
    this.code.set(code)
    this.actionError.set('')
    this.feedback.set(null)
  }
  useSample() {
    this.dismiss()
    this.useCode(this.selection())
    this.parcelInput?.nativeElement.focus()
  }
  cameraRead(code: string) {
    this.useCode(code)
    this.feedback.set({ text: code + ' leído. Revisa el estado y confirma el registro.', tone: 'success' })
  }
  async scan() {
    if (this.busy()) return
    const code = this.code().trim().toUpperCase(),
      note = this.condition() === 'damaged' ? this.note().trim() : ''
    this.feedback.set(null)
    this.actionError.set('')
    if (!code) {
      this.actionError.set('Introduce o escanea el código del bulto.')
      return
    }
    if (this.condition() === 'damaged' && !note) {
      this.actionError.set('Describe el daño antes de registrar el bulto.')
      return
    }
    this.scanSignals.prepare()
    this.busy.set(true)
    try {
      const result = await this.api.register(code, this.condition(), note)
      this.scanSignals.play(result.outcome)
      const parcel = result.session.parcels.find((p) => p.code === code)
      this.code.set(code)
      this.feedback.set(
        result.outcome === 'duplicate'
          ? {
              text: `${code} ya estaba registrado${parcel?.at ? ' a las ' + this.time(parcel.at) : ''}. El contador se mantiene.`,
              tone: 'caution',
            }
          : {
              text: `${code} registrado${parcel?.condition === 'damaged' ? ' con incidencia' : ''}. ${result.session.received} de ${result.session.expected} recibidos.`,
              tone: 'success',
            },
      )
    } catch (e) {
      this.actionError.set(this.errorText(e))
      void this.api.sync()
    } finally {
      this.busy.set(false)
    }
  }
  async confirmClose() {
    const session = this.session()
    if (!session || this.busy()) return
    this.actionError.set('')
    if (session.received < session.expected && !this.closeNote().trim()) {
      this.actionError.set('Indica el motivo para cerrar con bultos pendientes.')
      return
    }
    this.busy.set(true)
    try {
      await this.api.close(this.closeNote().trim())
      this.dismiss()
    } catch (e) {
      this.actionError.set(this.errorText(e))
      void this.api.sync()
    } finally {
      this.busy.set(false)
    }
  }
  async restart() {
    this.dismiss()
    this.view.set('supervision')
    this.code.set('')
    this.note.set('')
    this.condition.set('ok')
    this.filter.set('pending')
    this.query.set('')
    this.feedback.set(null)
    await this.boot(true)
  }
  private errorText(e: unknown) {
    return e instanceof Error ? e.message : 'La operación no se pudo completar. Vuelve a intentarlo.'
  }
}
