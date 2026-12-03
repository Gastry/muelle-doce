import { Injectable, OnDestroy } from '@angular/core'

const cues = {
  read: { hz: 1050, ms: 50, vibration: 30 },
  registered: { hz: 780, ms: 115, vibration: 85 },
  duplicate: { hz: 440, ms: 55, vibration: [45, 50, 45] },
}

@Injectable({ providedIn: 'root' })
export class ScanSignals implements OnDestroy {
  private context?: AudioContext

  // Mobile browsers unlock audio during the tap, before the camera or HTTP response arrives.
  prepare() {
    try {
      if (!window.AudioContext) return
      this.context ??= new AudioContext()
      if (this.context.state !== 'running') void this.context.resume().catch(() => {})
    } catch { /* The visual and haptic channels remain available. */ }
  }

  play(kind: keyof typeof cues) {
    const cue = cues[kind]
    try {
      navigator.vibrate?.(cue.vibration)
    } catch { /* Vibration can be disabled by the embedding browser. */ }
    const audio = this.context
    if (!audio || audio.state !== 'running') return
    try {
      const start = audio.currentTime
      this.tone(audio, start, cue.hz, cue.ms)
      if (kind === 'duplicate') this.tone(audio, start + 0.11, cue.hz, cue.ms)
    } catch { /* An interrupted audio session must not change the scan result. */ }
  }

  private tone(audio: AudioContext, start: number, hz: number, ms: number) {
    const end = start + ms / 1000
    const oscillator = audio.createOscillator()
    const gain = audio.createGain()
    oscillator.frequency.value = hz
    gain.gain.setValueAtTime(0, start)
    gain.gain.linearRampToValueAtTime(0.12, start + 0.006)
    gain.gain.exponentialRampToValueAtTime(0.001, end)
    oscillator.connect(gain).connect(audio.destination)
    oscillator.onended = () => { oscillator.disconnect(); gain.disconnect() }
    oscillator.start(start)
    oscillator.stop(end)
  }

  ngOnDestroy() {
    void this.context?.close().catch(() => {})
  }
}
