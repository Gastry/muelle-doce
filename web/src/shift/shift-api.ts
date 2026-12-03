import { ApiError } from '../session'

export type Strategy = 'keep' | 'balance'
export type Dock = 'A' | 'B' | 'C'
export interface Load {
  ref: string
  dock: Dock
  start: number
  end: number
  kind: 'ambient' | 'cold'
  status: 'unloading' | 'planned'
}
export interface Decision {
  revision: number
  at: string
  delay: number
  strategy: Strategy
  reason: string
  waitMinutes: number
  moved: number
}
export interface Shift {
  revision: number
  loads: Load[]
  history: Decision[]
}
export interface Plan {
  strategy: Strategy
  waitMinutes: number
  moved: number
  loads: Load[]
}
export interface Preview {
  revision: number
  delay: number
  plans: Plan[]
}
export interface Version<T> {
  value: T
  etag: string
}

export function hour(minute: number) {
  const total = 480 + minute
  return String(Math.floor(total / 60)).padStart(2, '0') + ':' + String(total % 60).padStart(2, '0')
}

export class ShiftApi {
  constructor(private readonly sessionId: string) {}
  read() {
    return this.request<Shift>('')
  }
  preview(delay: number) {
    return this.request<Preview>('/preview', { delay })
  }
  confirm(delay: number, strategy: Strategy, reason: string, etag: string) {
    return this.request<Shift>('/decisions', { delay, strategy, reason }, etag)
  }
  private async request<T>(path: string, body?: object, etag?: string): Promise<Version<T>> {
    const headers = new Headers({ Accept: 'application/json, application/problem+json' })
    if (body) headers.set('Content-Type', 'application/json')
    if (etag) headers.set('If-Match', etag)
    let response: Response
    try {
      response = await fetch('/api/sessions/' + encodeURIComponent(this.sessionId) + '/shift' + path, {
        method: body ? 'POST' : 'GET',
        headers,
        body: body ? JSON.stringify(body) : undefined,
        cache: 'no-store',
        signal: AbortSignal.timeout(20000),
      })
    } catch {
      throw new Error(
        'No se pudo contactar con el centro de operaciones. Revisa la conexión y vuelve a intentarlo.',
      )
    }
    const payload = await response.json().catch(() => null)
    if (!response.ok)
      throw new ApiError(
        response.status,
        payload?.detail || payload?.title || 'La operación no pudo completarse.',
      )
    const version = response.headers.get('ETag')
    if (!payload || !version || !/^"\d+"$/.test(version) || version !== '"' + payload.revision + '"')
      throw new Error('El servicio no devolvió una revisión verificable del turno.')
    return { value: payload as T, etag: version }
  }
}
