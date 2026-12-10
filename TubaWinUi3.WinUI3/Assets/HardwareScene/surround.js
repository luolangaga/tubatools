import * as THREE from 'three';
import { toonMaterial, softDisc, softBlobTexture } from './toon.js';

// Ambient stage dressing around the computer: a soft studio floor, floating cel-shaded pebbles and
// drifting dust. Everything is transparent-friendly, because the host page owns the background.
// Motion is event driven: it eases in while something happens and settles to a still frame,
// so an idle scene stops rendering instead of burning frames.
// Near-white clay pebbles with only a breath of tint, so the stage stays clean.
const PASTELS = [0xf3f0ea, 0xe3e9ef, 0xdde8e3, 0xeee7db, 0xe2e5ee, 0xeae4ea];
const smooth = t => { t = Math.max(0, Math.min(1, t)); return t * t * (3 - 2 * t); };

export function createSurround({ dark = false } = {}) {
  const group = new THREE.Group();
  group.name = 'surround';
  const faded = [];
  const track = (material, base) => { faded.push({ material, base }); return material; };

  const glow = softDisc(1, 1, 0xffffff, 0.4, [[0, 0.92], [0.35, 0.55], [0.72, 0.14], [1, 0]]);
  const shadow = softDisc(1, 1, 0x1d1a16, 0.24, [[0, 0.95], [0.42, 0.6], [0.78, 0.12], [1, 0]]);
  glow.position.y = 0.002; shadow.position.y = 0.004;
  // The stage catches the key light's real shadow, so the model sits on the page instead of floating.
  // It never writes depth, so the ink pass cannot trace the edge of this oversized plane.
  const catcher = new THREE.Mesh(new THREE.PlaneGeometry(40, 40), new THREE.ShadowMaterial({ opacity: 0.34, color: 0x1b1712, depthWrite: false }));
  catcher.rotation.x = -Math.PI / 2; catcher.position.y = 0.006; catcher.receiveShadow = true; catcher.renderOrder = -1;
  group.add(glow, shadow, catcher);
  track(catcher.material, 0.34);
  track(glow.material, 0.4); track(shadow.material, 0.24);

  // Deterministic layout: the stage looks the same on every launch.
  let seed = 20261;
  const random = () => { seed = (Math.imul(seed, 1664525) + 1013904223) >>> 0; return seed / 4294967296; };

  const pebbleGeometry = new THREE.IcosahedronGeometry(1, 3);
  const pebbles = [];
  for (let i = 0; i < 11; i++) {
    const resting = i < 5;
    const material = toonMaterial(PASTELS[i % PASTELS.length]);
    track(material, 1);
    const mesh = new THREE.Mesh(pebbleGeometry, material);
    mesh.castShadow = resting; mesh.receiveShadow = true;
    const size = resting ? 0.07 + random() * 0.07 : 0.045 + random() * 0.055;
    mesh.scale.set(size * (0.88 + random() * 0.34), size * (0.74 + random() * 0.26), size * (0.88 + random() * 0.34));
    mesh.rotation.set(random() * 3, random() * 3, random() * 3);
    group.add(mesh);
    pebbles.push({
      mesh, resting, size, angle: random() * Math.PI * 2, radius: resting ? 1.08 + random() * 0.42 : 1.22 + random() * 0.6,
      height: resting ? 0.02 : 0.18 + random() * 0.85, rate: (random() < 0.5 ? -1 : 1) * (0.05 + random() * 0.09),
      bob: 0.4 + random() * 0.9, phase: random() * 6.28, delay: i * 0.06, spin: (random() - 0.5) * 0.5,
    });
  }

  const moteCount = 46;
  const motePositions = new Float32Array(moteCount * 3);
  const moteSeeds = Array.from({ length: moteCount }, () => ({ angle: random() * 6.28, radius: 0.35 + random() * 1.25, height: random(), speed: 0.04 + random() * 0.08, sway: random() * 6.28 }));
  const moteGeometry = new THREE.BufferGeometry();
  moteGeometry.setAttribute('position', new THREE.BufferAttribute(motePositions, 3));
  const moteMaterial = new THREE.PointsMaterial({ map: softBlobTexture(), size: 0.085, sizeAttenuation: true, transparent: true, opacity: 0.34, depthWrite: false, toneMapped: false });
  track(moteMaterial, 0.34);
  const motes = new THREE.Points(moteGeometry, moteMaterial);
  motes.frustumCulled = false;
  group.add(motes);

  let radius = 2.6, phase = 0, energy = 0, intro = 0, last = 0, opacity = 1, theme = { dark };
  const settle = 1.2;

  function setTheme(next) {
    theme = { dark: !!next };
    glow.material.color.set(theme.dark ? 0x3f6d8c : 0xfff6ea);
    shadow.material.color.set(theme.dark ? 0x000000 : 0x1d1a16);
    moteMaterial.color.set(theme.dark ? 0xbcd8ee : 0x8fb0c8);
    for (const entry of faded) entry.material.opacity = entry.base * opacity * (entry.material === glow.material ? (theme.dark ? 0.55 : 1) : 1);
  }

  function fit(center, nextRadius, floorY = 0) {
    radius = Math.max(0.6, nextRadius);
    group.position.set(center.x, floorY, center.z);
    glow.scale.setScalar(radius * 3.5);
    shadow.scale.setScalar(radius * 1.7);
    place(0);
  }

  function place() {
    for (const pebble of pebbles) {
      const angle = pebble.angle + (pebble.resting ? 0 : phase * pebble.rate);
      const r = radius * pebble.radius;
      const lift = pebble.resting ? 0 : Math.sin(phase * pebble.bob + pebble.phase) * radius * 0.045;
      pebble.mesh.position.set(Math.cos(angle) * r, pebble.height * radius + lift + (pebble.resting ? pebble.baseScale.y * .92 : 0), Math.sin(angle) * r);
      const appear = Math.max(0.0001, smooth((intro - pebble.delay) / 0.55) * opacity);
      pebble.mesh.scale.copy(pebble.baseScale).multiplyScalar(appear);
    }
    for (let i = 0; i < moteCount; i++) {
      const s = moteSeeds[i];
      const y = ((s.height + phase * s.speed) % 1) * radius * 1.5;
      const angle = s.angle + Math.sin(phase * 0.6 + s.sway) * 0.35;
      const r = radius * s.radius;
      motePositions[i * 3] = Math.cos(angle) * r;
      motePositions[i * 3 + 1] = y + 0.03;
      motePositions[i * 3 + 2] = Math.sin(angle) * r;
    }
    moteGeometry.attributes.position.needsUpdate = true;
  }

  function update(now) {
    // Decay and intro follow real time, so a slow frame rate cannot stretch the settle.
    const dt = Math.min(0.25, last ? (now - last) / 1000 : 1 / 60);
    last = now;
    energy = Math.max(0, energy - dt / settle);
    intro = Math.min(1, intro + dt / 1.4);
    const speed = smooth(energy);
    if (speed <= 0 && intro >= 1) return false;
    phase += dt * speed;
    for (const pebble of pebbles) if (!pebble.resting) pebble.mesh.rotation.y += dt * speed * pebble.spin;
    place();
    return true;
  }

  for (const pebble of pebbles) pebble.baseScale = pebble.mesh.scale.clone();
  setTheme(theme);

  return {
    group,
    update,
    fit,
    setTheme,
    wake(strength = 1) { energy = Math.max(energy, Math.min(1, strength)); },
    calm(strength = 0.3) { energy = Math.min(energy, strength); },
    restart() { intro = 0; energy = 1; last = 0; },
    finish() { intro = 1; energy = 0; last = 0; place(); },
    setOpacity(value) {
      if (value === opacity) return;
      opacity = value;
      group.visible = value > 0.01;
      for (const entry of faded) entry.material.opacity = entry.base * value * (entry.material === glow.material ? (theme.dark ? 0.55 : 1) : 1);
      for (const pebble of pebbles) pebble.mesh.scale.copy(pebble.baseScale).multiplyScalar(Math.max(0.0001, value));
    },
    state: () => ({ energy, intro, opacity, pebbles: pebbles.length, motes: moteCount, radius }),
    dispose() {
      pebbleGeometry.dispose(); moteGeometry.dispose(); catcher.geometry.dispose();
      for (const entry of faded) { entry.material.map?.dispose?.(); entry.material.dispose(); }
    },
  };
}
