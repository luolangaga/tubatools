// A finite celebration over the retained model. No opaque backdrop or render loop at rest.
// Ribbons are drawn as curled paper strips with a lit and a shaded face, plus long streamers
// and a little glitter, so the burst reads as crafted rather than as flat rectangles.
const RIBBON_COLORS = ['#58c9a4', '#f5b83d', '#f0705f', '#9d8be0', '#5aa9f5', '#f7d774', '#f08fbe'];
const DURATION = 3.5;
const FADE = 0.8;
// The unlit face of a paper strip is the same pigment in shade, never grey.
const mix = (hex, amount, towards) => {
  const n = parseInt(hex.slice(1), 16);
  const blend = c => Math.round(c + (towards - c) * amount);
  return `rgb(${blend(n >> 16)},${blend((n >> 8) & 255)},${blend(n & 255)})`;
};
const shade = (hex, amount) => mix(hex, amount, 24);
const highlight = (hex, amount) => mix(hex, amount, 255);

export class InspectionCompletionEffect {
  constructor() {
    this.canvas = document.createElement('canvas');
    this.canvas.setAttribute('aria-hidden', 'true');
    this.canvas.style.cssText = 'position:absolute;inset:0;width:100%;height:100%;pointer-events:none;display:none';
    document.body.append(this.canvas);
    this.active = false; this.running = false; this.reduced = false; this.dark = false; this.particles = [];
    this.started = 0; this.last = 0;
  }

  start({ reduced = false, dark = false } = {}) {
    this.active = true; this.reduced = reduced; this.dark = dark;
    this.started = performance.now(); this.last = this.started;
    this.running = !reduced; this.canvas.style.display = 'block';
    this.particles = [];
    if (reduced) return;
    let seed = 731;
    const random = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };
    // Two side cannons, mirrored, with a wide spread and staggered ignition.
    for (let i = 0; i < 96; i++) {
      const side = i % 2 ? 1 : -1;
      this.particles.push({
        kind: 'ribbon', delay: random() * 0.5,
        ox: side > 0 ? 0.9 : 0.1, oy: 0.96,
        vx: -side * (150 + random() * 430), vy: -(520 + random() * 620),
        w: 13 + random() * 15, h: 6 + random() * 5,
        spin: (random() - 0.5) * 9, angle: random() * Math.PI,
        flip: random() * 6.28, flipSpeed: 5 + random() * 7,
        sway: random() * 6.28, swaySpeed: 2 + random() * 3, swayAmp: 16 + random() * 34,
        color: RIBBON_COLORS[i % RIBBON_COLORS.length], depth: 0.55 + random() * 0.45,
      });
    }
    // Long streamers that unroll as they fall.
    for (let i = 0; i < 22; i++) {
      const side = i % 2 ? 1 : -1;
      this.particles.push({
        kind: 'streamer', delay: 0.05 + random() * 0.45,
        ox: side > 0 ? 0.92 : 0.08, oy: 0.94,
        vx: -side * (120 + random() * 320), vy: -(640 + random() * 520),
        length: 80 + random() * 100, width: 4 + random() * 3,
        sway: random() * 6.28, swaySpeed: 3 + random() * 3,
        color: RIBBON_COLORS[(i + 2) % RIBBON_COLORS.length], depth: 0.6 + random() * 0.4,
      });
    }
    // A light top shower of glitter that drifts down through the whole frame.
    for (let i = 0; i < 44; i++) {
      this.particles.push({
        kind: 'glitter', delay: 0.15 + random() * 1.1,
        ox: 0.08 + random() * 0.84, oy: -0.04,
        vx: (random() - 0.5) * 60, vy: 110 + random() * 150,
        size: 2.6 + random() * 3, twinkle: random() * 6.28, twinkleSpeed: 7 + random() * 9,
        color: i % 4 ? RIBBON_COLORS[i % RIBBON_COLORS.length] : '#ffcf5a', depth: 0.5 + random() * 0.5,
      });
    }
    // A slow fall of paper from above, so the middle of the frame is not left empty.
    for (let i = 0; i < 40; i++) {
      this.particles.push({
        kind: 'ribbon', delay: 0.25 + random() * 1.5,
        ox: 0.06 + random() * 0.88, oy: -0.06,
        vx: (random() - 0.5) * 90, vy: 120 + random() * 190,
        w: 11 + random() * 13, h: 5 + random() * 5,
        spin: (random() - 0.5) * 7, angle: random() * Math.PI,
        flip: random() * 6.28, flipSpeed: 4 + random() * 6,
        sway: random() * 6.28, swaySpeed: 2 + random() * 3, swayAmp: 22 + random() * 40,
        color: RIBBON_COLORS[(i + 3) % RIBBON_COLORS.length], depth: 0.5 + random() * 0.5,
      });
    }
  }

  stop() { this.active = this.running = false; this.particles = []; this.canvas.style.display = 'none'; }

  update(now) {
    if (!this.active) return false;
    const width = Math.max(1, innerWidth), height = Math.max(1, innerHeight), ratio = Math.min(2, devicePixelRatio || 1);
    if (this.canvas.width !== Math.round(width * ratio) || this.canvas.height !== Math.round(height * ratio)) {
      this.canvas.width = Math.round(width * ratio); this.canvas.height = Math.round(height * ratio);
    }
    const ctx = this.canvas.getContext('2d');
    ctx.setTransform(ratio, 0, 0, ratio, 0, 0);
    ctx.clearRect(0, 0, width, height);
    const elapsed = Math.max(0, (now - this.started) / 1000);
    const dt = Math.min(0.1, Math.max(0, (now - (this.last || now)) / 1000));
    this.last = now;
    const arrival = this.reduced ? 1 : Math.min(1, elapsed / 0.9);
    const unit = Math.max(0.6, Math.min(width, height) / 640);

    // A quiet elliptical contact glow, with two settling ripples.
    ctx.save(); ctx.translate(width * 0.5, height * 0.89); ctx.scale(1, 0.16);
    const radius = Math.min(width * 0.3, height * 0.8), halo = ctx.createRadialGradient(0, 0, radius * 0.22, 0, 0, radius);
    halo.addColorStop(0, 'rgba(115,199,165,0)');
    halo.addColorStop(0.62, `rgba(115,199,165,${arrival * (this.dark ? 0.15 : 0.1)})`);
    halo.addColorStop(1, 'rgba(115,199,165,0)');
    ctx.fillStyle = halo; ctx.beginPath(); ctx.arc(0, 0, radius, 0, Math.PI * 2); ctx.fill();
    if (!this.reduced) for (const [offset, strength] of [[0, 0.26], [0.28, 0.16]]) {
      const progress = (elapsed - offset) / 1.7;
      if (progress < 0 || progress > 1) continue;
      ctx.strokeStyle = `rgba(151,211,184,${(1 - progress) * strength})`;
      ctx.lineWidth = 1.2 + (1 - progress) * 1.6;
      ctx.beginPath(); ctx.arc(0, 0, radius * (0.55 + 0.5 * progress), 0, Math.PI * 2); ctx.stroke();
    }
    ctx.restore();

    if (this.reduced || elapsed >= DURATION) {
      this.running = false;
      this.particles = [];
      return false;
    }

    const fade = Math.min(1, (DURATION - elapsed) / FADE);
    const gravity = 980 * unit;
    for (const p of this.particles) {
      const t = elapsed - p.delay;
      if (t < 0) continue;
      if (p.x === undefined) { p.x = width * p.ox; p.y = height * p.oy; }
      // Air drag slows the burst quickly; flutter takes over as the paper falls.
      p.vx *= Math.exp(-1.7 * dt);
      p.vy = p.vy * Math.exp(-0.9 * dt) + gravity * dt * (p.kind === 'glitter' ? 0.25 : 0.72);
      p.x += (p.vx + Math.sin(t * p.swaySpeed + p.sway) * (p.swayAmp || 0)) * dt;
      p.y += p.vy * dt;
      if (p.y > height + 60 || p.x < -80 || p.x > width + 80) continue;
      const alpha = fade * (p.kind === 'glitter' ? 0.5 + 0.5 * Math.sin(t * p.twinkleSpeed + p.twinkle) : 1);
      ctx.save();
      ctx.globalAlpha = Math.max(0, Math.min(1, alpha)) * (0.72 + 0.28 * p.depth);
      if (p.kind === 'ribbon') this.ribbon(ctx, p, t, unit);
      else if (p.kind === 'streamer') this.streamer(ctx, p, t, unit);
      else this.glitter(ctx, p, t, unit);
      ctx.restore();
    }
    this.running = true;
    return true;
  }

  ribbon(ctx, p, t, unit) {
    const w = p.w * unit * (0.62 + 0.38 * p.depth), h = p.h * unit;
    const face = Math.cos(p.flip + t * p.flipSpeed);
    const base = ctx.globalAlpha;
    ctx.translate(p.x, p.y);
    ctx.rotate(p.angle + p.spin * t * 0.35);
    // A soft offset copy gives the strip thickness without a blur filter.
    ctx.globalAlpha = base * 0.18; ctx.fillStyle = '#1b1712';
    ctx.fillRect(-w / 2 + 2 * unit, -h / 2 + 3 * unit, w, h);
    ctx.globalAlpha = base;
    ctx.scale(1, Math.max(0.2, Math.abs(face)));
    const lit = face > 0;
    const edge = lit ? p.color : shade(p.color, 0.4);
    const gradient = ctx.createLinearGradient(-w / 2, 0, w / 2, 0);
    gradient.addColorStop(0, edge);
    gradient.addColorStop(0.5, lit ? highlight(p.color, 0.55) : p.color);
    gradient.addColorStop(1, edge);
    ctx.globalAlpha = base * (lit ? 1 : 0.85);
    ctx.fillStyle = gradient;
    ctx.beginPath();
    ctx.roundRect(-w / 2, -h / 2, w, h, Math.min(h / 2, 2 * unit));
    ctx.fill();
  }

  streamer(ctx, p, t, unit) {
    const length = p.length * unit, width = p.width * unit;
    ctx.translate(p.x, p.y);
    ctx.lineCap = 'round'; ctx.lineJoin = 'round';
    ctx.strokeStyle = p.color; ctx.lineWidth = width;
    ctx.beginPath();
    const steps = 9;
    for (let i = 0; i <= steps; i++) {
      const f = i / steps;
      // The tail lags behind the head and waves in the airflow.
      const x = Math.sin(f * 4.2 + t * p.swaySpeed + p.sway) * width * 2.4 * f;
      const y = f * length;
      if (i) ctx.lineTo(x, y); else ctx.moveTo(x, y);
    }
    ctx.stroke();
    ctx.strokeStyle = 'rgba(255,255,255,0.34)'; ctx.lineWidth = Math.max(1, width * 0.28);
    ctx.stroke();
  }

  glitter(ctx, p, t, unit) {
    const size = p.size * unit * (0.7 + 0.5 * Math.abs(Math.sin(t * p.twinkleSpeed * 0.5 + p.twinkle)));
    ctx.translate(p.x, p.y);
    ctx.rotate(t * 1.3 + p.twinkle);
    ctx.fillStyle = p.color;
    ctx.beginPath();
    // A four-point sparkle rather than a dot.
    ctx.moveTo(0, -size * 1.6); ctx.quadraticCurveTo(size * 0.2, -size * 0.2, size * 1.6, 0);
    ctx.quadraticCurveTo(size * 0.2, size * 0.2, 0, size * 1.6);
    ctx.quadraticCurveTo(-size * 0.2, size * 0.2, -size * 1.6, 0);
    ctx.quadraticCurveTo(-size * 0.2, -size * 0.2, 0, -size * 1.6);
    ctx.fill();
  }

  state() { return { active: this.active, running: this.running, reduced: !!this.reduced, particles: this.particles.length }; }
  dispose() { this.stop(); this.canvas.remove(); }
}
