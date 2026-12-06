import { Injectable, OnDestroy, signal } from '@angular/core'
import type { HubConnection } from '@microsoft/signalr'

export type Condition = 'pending' | 'ok' | 'damaged'
export interface Parcel {
  code: string
  condition: Condition
  note: string
  at: string | null
}
export interface DockEvent {
  kind: 'opened' | 'scan' | 'close'
  code: string
  note: string
  at: string
}
export interface Reception {
  id: string
  reference: string
  expected: number
  received: number
  damaged: number
  closed: boolean
  closeNote: string
  parcels: Parcel[]
  events: DockEvent[]
}
export interface ScanResult {
  outcome: 'registered' | 'duplicate'
  session: Reception
}

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
  ) {
    super(message)
  }
}

@Injectable({ providedIn: 'root' })
export class ReceptionService implements OnDestroy {
  readonly session = signal<Reception | null>(null)
  readonly storage = signal('')
  readonly invalidation = signal(0)
  readonly connection = signal<'joining' | 'live' | 'poll' | 'offline'>('joining')
  private hub: HubConnection | null = null
  private timer = 0
  private generation = 0
  private syncing = false
  private pairingSample?: Promise<string>
  private startupProbe?: Promise<unknown>

  prepareService(): Promise<unknown> {
    this.startupProbe ??= this.request('/api/capabilities', 'GET', undefined, 30000)
      .finally(() => { this.startupProbe = undefined })
    return this.startupProbe
  }

  private async openReception(id: string | null = null): Promise<Reception> {
    // Azure can return a gateway error while the container and its database resume.
    // Only the read-only probe can be repeated automatically.
    const deadline = Date.now() + 90000
    for (let attempt = 1; ; attempt++) {
      try {
        await this.prepareService()
        break
      } catch (error) {
        const transient = !(error instanceof ApiError) || [502, 503, 504, 520, 521, 522, 523, 524].includes(error.status)
        const delay = Math.min(attempt * 2000, 10000)
        if (!transient || !navigator.onLine || Date.now() + delay >= deadline) throw error
        await new Promise(resolve => setTimeout(resolve, delay))
      }
    }
    return id
      ? this.request<Reception>('/api/sessions/' + encodeURIComponent(id), 'GET', undefined, 90000)
      : this.request<Reception>('/api/sessions', 'POST', undefined, 90000)
  }

  pairingSampleId(): Promise<string> {
    this.pairingSample ??= this.openReception()
      .then(reception => reception.id)
      .catch(error => {
        this.pairingSample = undefined
        throw error
      })
    return this.pairingSample
  }

  async open(id: string | null): Promise<Reception> {
    const epoch = ++this.generation
    this.disconnect()
    this.session.set(null)
    this.storage.set('')
    this.connection.set('joining')
    const value = await this.openReception(id)
    if (epoch === this.generation) {
      this.session.set(value)
      this.connection.set('poll')
      this.timer = window.setInterval(() => {
        if (!document.hidden) void this.sync(epoch)
      }, 2200)
      void this.connect(epoch, value.id)
    }
    return value
  }

  async register(code: string, condition: 'ok' | 'damaged', note: string): Promise<ScanResult> {
    const url = this.sessionUrl()
    const result = await this.request<ScanResult>(url + '/scans', 'POST', { code, condition, note })
    this.apply(result.session)
    return result
  }

  async tryDoubleScan(code: string) {
    const initial = await this.openReception()
    const path = '/api/sessions/' + encodeURIComponent(initial.id)
    const scan = () => this.request<ScanResult>(path + '/scans', 'POST', { code, condition: 'ok' })
    const readings = await Promise.all([scan(), scan()])
    const saved = await this.request<Reception>(path)
    const events = saved.events.filter(event => event.kind === 'scan' && event.code === code).length
    const outcomes = readings.map(reading => reading.outcome)
    return {
      outcomes, events, id: saved.id, before: initial.received, after: saved.received,
      verified: outcomes.includes('registered') && outcomes.includes('duplicate') &&
        events === 1 && saved.received === initial.received + 1,
    }
  }

  async close(note: string): Promise<void> {
    this.apply(await this.request<Reception>(this.sessionUrl() + '/close', 'POST', { note }))
  }

  async sync(epoch = this.generation): Promise<void> {
    if (!this.session() || this.syncing || epoch !== this.generation) return
    this.syncing = true
    try {
      const current = await this.request<Reception>(this.sessionUrl())
      if (epoch !== this.generation) return
      this.apply(current)
      this.connection.set(this.hub?.state === 'Connected' ? 'live' : 'poll')
    } catch {
      if (epoch === this.generation) this.connection.set('offline')
    } finally {
      this.syncing = false
    }
  }

  private apply(incoming: Reception) {
    const current = this.session()
    if (
      current?.id !== incoming.id ||
      current.received > incoming.received ||
      (current.closed && !incoming.closed)
    )
      return
    if (current.received !== incoming.received || current.closed !== incoming.closed)
      this.session.set(incoming)
  }

  private sessionUrl() {
    const session = this.session()
    if (!session) throw new Error('Abre una recepción para continuar.')
    return '/api/sessions/' + encodeURIComponent(session.id)
  }

  private async connect(epoch: number, id: string) {
    try {
      const capabilities = await this.request<{ signalR: boolean; storage: string }>('/api/capabilities')
      if (epoch !== this.generation) return
      this.storage.set(capabilities.storage)
      if (!capabilities.signalR) return
      const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr')
      if (epoch !== this.generation) return
      const hub = new HubConnectionBuilder()
        .withUrl('/hubs/recepciones')
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Error)
        .build()
      this.hub = hub
      hub.on('changed', () => {
        if (epoch !== this.generation) return
        this.invalidation.update((value) => value + 1)
        void this.sync(epoch)
      })
      hub.onreconnecting(() => {
        if (epoch === this.generation) this.connection.set('poll')
      })
      hub.onreconnected(async () => {
        if (epoch !== this.generation) return
        try {
          await hub.invoke('Join', id)
          await this.sync(epoch)
        } catch {
          this.connection.set('poll')
        }
      })
      await hub.start()
      await hub.invoke('Join', id)
      if (epoch === this.generation) this.connection.set('live')
    } catch {
      if (epoch === this.generation) this.connection.set('poll')
    }
  }

  private async request<T>(url: string, method = 'GET', body?: unknown, timeoutMs = 20000): Promise<T> {
    let response: Response
    try {
      response = await fetch(url, {
        method,
        cache: 'no-store',
        signal: AbortSignal.timeout(timeoutMs),
        headers:
          body === undefined
            ? { Accept: 'application/json' }
            : { Accept: 'application/json', 'Content-Type': 'application/json' },
        body: body === undefined ? undefined : JSON.stringify(body),
      })
    } catch {
      throw new Error('No se pudo contactar con el servicio. Comprueba la conexión y vuelve a intentarlo.')
    }
    if (!response.ok) {
      const payload = await response.json().catch(() => null)
      throw new ApiError(response.status, payload?.message || 'El servicio no pudo completar la operación.')
    }
    if (!(response.headers.get('Content-Type') || '').includes('json'))
      throw new Error('La API de recepciones todavía no está disponible.')
    return (await response.json()) as T
  }

  private disconnect() {
    window.clearInterval(this.timer)
    if (this.hub) void this.hub.stop().catch(() => {})
    this.hub = null
  }
  ngOnDestroy() {
    this.generation++
    this.disconnect()
  }
}
