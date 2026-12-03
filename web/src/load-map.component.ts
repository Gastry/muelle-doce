import { Component, ElementRef, afterRenderEffect, input, viewChild } from '@angular/core'
import { Parcel } from './session'

type Point = [number, number]

@Component({
  selector: 'dock-load-map',
  template:
    '<canvas #drawing width="720" height="438" role="img" [attr.aria-label]="description()"></canvas>',
  styles: [
    ':host{display:block;width:100%;height:100%;min-height:0}canvas{display:block;width:100%;height:100%;object-fit:contain}',
  ],
})
export class LoadMapComponent {
  parcels = input.required<Parcel[]>()
  private drawing = viewChild.required<ElementRef<HTMLCanvasElement>>('drawing')

  description() {
    const cargo = this.parcels()
    return (
      'Plano de carga. ' +
      cargo.filter((parcel) => parcel.condition !== 'pending').length +
      ' de ' +
      cargo.length +
      ' posiciones recibidas.'
    )
  }

  constructor() {
    afterRenderEffect(() => this.draw(this.drawing().nativeElement, this.parcels()))
  }

  private draw(canvas: HTMLCanvasElement, parcels: Parcel[]) {
    const ctx = canvas.getContext('2d')
    if (!ctx) return
    ctx.setTransform(2, 0, 0, 2, 0, 0)
    ctx.clearRect(0, 0, 360, 219)
    const p = (x: number, y: number, z = 0): Point => [157 + (x - y) * 35, 37 + (x + y) * 16 - z]
    const poly = (points: Point[], fill: string, stroke?: string) => {
      ctx.beginPath()
      points.forEach(([x, y], i) => (i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)))
      ctx.closePath()
      ctx.fillStyle = fill
      ctx.fill()
      if (stroke) {
        ctx.strokeStyle = stroke
        ctx.lineWidth = 0.85
        ctx.stroke()
      }
    }
    const line = (a: Point, b: Point, color: string, w = 1) => {
      ctx.beginPath()
      ctx.moveTo(...a)
      ctx.lineTo(...b)
      ctx.strokeStyle = color
      ctx.lineWidth = w
      ctx.stroke()
    }
    for (let i = -5; i < 10; i++) {
      line(p(i, -4), p(i, 9), '#85a59320', 0.55)
      line(p(-5, i), p(10, i), '#85a59320', 0.55)
    }

    // The slats occupy the same coordinate system as the twelve numbered bays.
    for (let r = 0; r < 6; r++) {
      const y = -0.07 + r * 0.54
      poly([p(-0.08, y, -12), p(4.09, y, -12), p(4.09, y + 0.4, -12), p(-0.08, y + 0.4, -12)], '#786854')
      poly(
        [p(-0.08, y + 0.4, -12), p(4.09, y + 0.4, -12), p(4.09, y + 0.4, -16), p(-0.08, y + 0.4, -16)],
        '#504a3e',
      )
      poly([p(4.09, y, -12), p(4.09, y + 0.4, -12), p(4.09, y + 0.4, -16), p(4.09, y, -16)], '#9a876d')
    }
    const sorted = parcels
      .map((parcel, i) => ({ parcel, x: i % 4, y: Math.floor(i / 4) }))
      .sort((a, b) => a.x + a.y - b.x - b.y)
    for (const { parcel, x, y } of sorted) {
      const x0 = x + 0.035,
        x1 = x + 0.965,
        y0 = y + 0.035,
        y1 = y + 0.965,
        base = -10
      const pending = parcel.condition === 'pending',
        damaged = parcel.condition === 'damaged'
      const h = pending ? -7 : 19
      const top = damaged ? '#ffbb8f' : ['#e2cb95', '#dcc48b', '#d4bd87'][(x + y) % 3]
      if (pending) {
        ctx.setLineDash([3, 2])
        poly([p(x0, y0, h), p(x1, y0, h), p(x1, y1, h), p(x0, y1, h)], '#344739', '#d5ec83')
        ctx.setLineDash([])
        const [tx, ty] = p(x + 0.52, y + 0.52, h)
        ctx.save()
        ctx.translate(tx, ty)
        ctx.rotate(0.43)
        ctx.fillStyle = '#e3f99a'
        ctx.font = 'bold 8px monospace'
        ctx.textAlign = 'center'
        ctx.fillText(parcel.code.slice(-2), 0, 3)
        ctx.restore()
        continue
      }
      poly(
        [p(x0, y1, h), p(x1, y1, h), p(x1, y1, base), p(x0, y1, base)],
        damaged ? '#b8774b' : '#b59b68',
        '#665e46',
      )
      poly(
        [p(x1, y0, h), p(x1, y1, h), p(x1, y1, base), p(x1, y0, base)],
        damaged ? '#935d44' : '#947f58',
        '#625b46',
      )
      poly([p(x0, y0, h), p(x1, y0, h), p(x1, y1, h), p(x0, y1, h)], top, '#8e805e')
      poly([p(x + 0.42, y0, h), p(x + 0.57, y0, h), p(x + 0.57, y1, h), p(x + 0.42, y1, h)], '#c6a673')
      poly(
        [p(x + 0.42, y1, h), p(x + 0.57, y1, h), p(x + 0.57, y1, h - 8), p(x + 0.42, y1, h - 8)],
        '#998151',
      )
      poly([p(x + 0.12, y1, 10), p(x + 0.36, y1, 10), p(x + 0.36, y1, 1), p(x + 0.12, y1, 1)], '#f1e8cc')
      for (let j = 0; j < 4; j++)
        line(
          p(x + 0.145 + j * 0.04, y1, 8.1),
          p(x + 0.145 + j * 0.04, y1, 3),
          '#504d3b',
          j % 3 === 0 ? 1 : 0.6,
        )
      line(p(x1, y + 0.14, 6), p(x1, y + 0.36, 6), '#6b6049', 1.25)
      line(p(x1, y + 0.14, 4), p(x1, y + 0.29, 4), '#6b6049', 0.7)
    }
    const railA = p(0, 3.55, -17),
      railB = p(4, 3.55, -17)
    line(railA, railB, '#b4c6a9', 0.65)
    for (const [x, y] of [railA, railB]) line([x - 2, y + 2], [x + 2, y - 2], '#b4c6a9', 0.9)
    const mx = (railA[0] + railB[0]) / 2,
      my = (railA[1] + railB[1]) / 2
    ctx.save()
    ctx.translate(mx, my + 10)
    ctx.rotate(0.43)
    ctx.fillStyle = '#becbbc'
    ctx.font = '7px monospace'
    ctx.textAlign = 'center'
    ctx.fillText('4 × 3 POSICIONES', 0, 0)
    ctx.restore()
  }
}
