import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js';
import { keyboardLayout, spring, IDLE_MS } from './layout.js';
import { toonMaterial, softDisc } from '../HardwareScene/toon.js';

// Shares the caller's renderer; owns only its scene resources and input listeners.
// The keyboard, desk and props are authored in the same cel-shaded language as the computer scene.
export function createKeyboardScene({ renderer, invalidate, post = () => {}, offset = 0, scale = 1, floor = true, lighting = true }) {
const scene = new THREE.Group(); scene.position.z = offset; scene.scale.setScalar(scale);
const camera = new THREE.PerspectiveCamera(34, 1, .1, 200);
if (lighting) scene.add(new THREE.HemisphereLight(0xffffff, 0xd4dde9, 1.0));
const keyLight = new THREE.DirectionalLight(0xffffff, 2.25);
keyLight.position.set(-9, 15, 9); keyLight.castShadow = true;
keyLight.shadow.mapSize.set(1024, 1024); keyLight.shadow.camera.left = -18; keyLight.shadow.camera.right = 18;
keyLight.shadow.camera.top = 18; keyLight.shadow.camera.bottom = -18;
keyLight.shadow.camera.near = 4; keyLight.shadow.camera.far = 48; keyLight.shadow.camera.updateProjectionMatrix();
keyLight.shadow.normalBias = .035; keyLight.shadow.bias = -.00015; keyLight.shadow.radius = 2;
if (lighting) scene.add(keyLight);
const fill = new THREE.DirectionalLight(0xffffff, .35); fill.position.set(10, 7, -7); if (lighting) scene.add(fill);

const clay = (color) => toonMaterial(color);
const groundMaterial = clay(0xdfe5e2, { rough: .95, bump: .02, freq: .22 });
const ground = new THREE.Mesh(new THREE.PlaneGeometry(200, 200), groundMaterial);
ground.rotation.x = -Math.PI / 2; ground.position.y = -5.2; ground.receiveShadow = true; if (floor) scene.add(ground);

// Desk: one slab, a soft mat under the keyboard, and a few props.
const deskTop = clay(0xcbb596), deskEdge = clay(0xa98f6e), matMaterial = clay(0x6f879c, { bump: .01 });
const props = new THREE.Group(); scene.add(props);
function solid(geometry, material, x, y, z) {
  const m = new THREE.Mesh(geometry, material); m.position.set(x, y, z); m.castShadow = true; m.receiveShadow = true; props.add(m); return m;
}
solid(new RoundedBoxGeometry(34, .7, 15, 4, .32), deskTop, 0, -.6, 0);
solid(new RoundedBoxGeometry(26.5, .16, 9.6, 4, .07), matMaterial, 0, -.18, .1);
{
  const legs = [];
  for (const x of [-14.5, 14.5]) for (const z of [-5.6, 5.6]) legs.push(new THREE.CylinderGeometry(.55, .42, 4.3, 20).translate(x, -3.1, z));
  const merged = mergeGeometries(legs); legs.forEach(g => g.dispose());
  solid(merged, deskEdge, 0, 0, 0);
}
{
  // Mug with a rolled rim and handle, a coaster, a notepad, a pencil and a small plant.
  const mugProfile = [[0, 0], [1.05, 0], [1.18, .12], [1.2, 1.5], [1.12, 1.62], [1.02, 1.6], [1.0, .22], [0, .2]].map(([r, y]) => new THREE.Vector2(r, y));
  const mug = new THREE.LatheGeometry(mugProfile, 32);
  const handle = new THREE.TorusGeometry(.5, .13, 12, 24, Math.PI).rotateZ(-Math.PI / 2).translate(1.22, .82, 0);
  solid(mergeGeometries([mug, handle]), clay(0xe8765a), 9.2, -.17, -5.3);
  solid(new THREE.CylinderGeometry(1.5, 1.5, .12, 32), clay(0x3d4554), 9.2, -.19, -5.3);
  solid(new RoundedBoxGeometry(2.6, .28, 3.4, 3, .1), clay(0xe3a53c), -12.4, -.1, .4).rotation.y = .18;
  solid(new RoundedBoxGeometry(2.6, .05, 3.4, 3, .02), clay(0xf3ead2), -12.4, .07, .4).rotation.y = .18;
  const pencil = mergeGeometries([
    new THREE.CylinderGeometry(.16, .16, 3.4, 14).rotateZ(Math.PI / 2),
    new THREE.ConeGeometry(.16, .5, 14).rotateZ(-Math.PI / 2).translate(1.95, 0, 0),
  ]);
  solid(pencil, clay(0x5b9fe8), 3.4, .02, 5.4).rotation.y = -.5;
  solid(new THREE.LatheGeometry([[0, 0], [.7, 0], [.82, .1], [.95, 1.0], [.88, 1.08], [0, 1.0]].map(([r, y]) => new THREE.Vector2(r, y)), 28), clay(0xe6e0d4), -9.2, -.17, -5.4);
  const leaves = [];
  for (let i = 0; i < 7; i++) {
    const a = i * Math.PI * 2 / 7, tilt = .35 + (i % 3) * .16;
    leaves.push(new THREE.SphereGeometry(.42, 14, 10).scale(1, 2.1, .5).rotateZ(tilt).rotateY(a).translate(Math.cos(a) * .3, 1.5 + (i % 2) * .28, Math.sin(a) * .3));
  }
  solid(mergeGeometries(leaves), clay(0x4fb88f, { bump: .02 }), -9.2, -.17, -5.4);
}
// A soft contact shadow keeps the keyboard grounded even where the shadow map is not updated.
const contact = softDisc(30, 13, 0x241c14, .34, [[0, .92], [.5, .56], [.82, .14], [1, 0]]);
contact.position.set(0, -.09, .2); scene.add(contact);
// The key light's cast shadow is caught on a dedicated plane just above the desk slab.
const deskShadow = new THREE.Mesh(new THREE.PlaneGeometry(33.6, 14.6), new THREE.ShadowMaterial({ opacity: .2, color: 0x2a2018, depthWrite: false }));
deskShadow.rotation.x = -Math.PI / 2; deskShadow.position.y = -.246; deskShadow.receiveShadow = true; scene.add(deskShadow);

let board, capMeshes = [], labelGeometry, compact = false, dark = false, accent = new THREE.Color('#1677b9');
const keys = new Map(), visited = new Set(), held = new Set();
const baseColor = new THREE.Color(), pressedColor = new THREE.Color();
const testedTint = new THREE.Color('#7fd8b4'), pressedTint = new THREE.Color('#123d63');
const restingLegend = new THREE.Color('#2b3338'), pressedLegend = new THREE.Color('#f7fbff');
let shadowsDirty = true;
let lastTick = 0, idleTimer = 0, focused = null, disposed = false, active = true;
let lastLabel = '等待按键', viewLabel = '半俯视 · 全景';
let reduced = matchMedia('(prefers-reduced-motion: reduce)').matches;
const motionQuery = matchMedia('(prefers-reduced-motion: reduce)');
const onMotion = e => { reduced = e.matches; requestFrame(); };
motionQuery.addEventListener('change', onMotion);
const pose = [0, 17, 19, 0, 0, 0], velocity = [0, 0, 0, 0, 0, 0];
let target = [...pose];
const atlas = document.createElement('canvas'); atlas.width = 2048; atlas.height = 1024;
const atlasTexture = new THREE.CanvasTexture(atlas); atlasTexture.colorSpace = THREE.SRGBColorSpace;
atlasTexture.magFilter = THREE.LinearFilter; atlasTexture.minFilter = THREE.LinearMipmapLinearFilter;
atlasTexture.anisotropy = Math.min(16, renderer.capabilities.getMaxAnisotropy());
const legendMaterial = new THREE.MeshBasicMaterial({ map: atlasTexture, vertexColors: true, transparent: true, toneMapped: false, depthWrite: false, polygonOffset: true, polygonOffsetFactor: -1 });
const raycaster = new THREE.Raycaster(), pointer = new THREE.Vector2(), instancePose = new THREE.Object3D();

function mesh(geometry, material, parent, x, y, z) {
  const m = new THREE.Mesh(geometry, material); m.position.set(x, y, z); m.castShadow = true; m.receiveShadow = true; parent.add(m); return m;
}

// A sculpted keycap: rounded edges, a slightly narrower top and a shallow dish.
function capGeometry(w, h) {
  const width = w - .12, depth = h - .12;
  const geometry = new RoundedBoxGeometry(width, .3, depth, 3, Math.min(.11, Math.min(width, depth) * .3));
  const p = geometry.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const upper = THREE.MathUtils.clamp(p.getY(i) / .3 + .5, 0, 1);
    const inset = 1 - .075 * upper;
    const reach = (Math.abs(p.getX(i)) / (width / 2)) ** 2 + (Math.abs(p.getZ(i)) / (depth / 2)) ** 2;
    const dish = upper > .98 ? .018 * (1 - Math.min(1, reach)) : 0;
    p.setXYZ(i, p.getX(i) * inset, p.getY(i) - dish, p.getZ(i) * inset);
  }
  geometry.computeVertexNormals();
  return geometry;
}

function build() {
  if (board) {
    scene.remove(board);
    const materials = new Set();
    board.traverse(o => { if (o.isInstancedMesh) o.dispose(); if (o.isMesh) { o.geometry.dispose(); if (o.material !== legendMaterial) materials.add(o.material); } });
    materials.forEach(m => m.dispose());
  }
  board = new THREE.Group(); scene.add(board); keys.clear();
  const defs = keyboardLayout(compact), width = compact ? 18.5 : 23;
  board.position.set(-width / 2, 0, -3.2);
  const shell = clay(0x3f4654), tray = clay(0x2a313b), port = clay(0x242a33);
  mesh(new RoundedBoxGeometry(width + .5, .35, 6.9, 4, .14), shell, board, width / 2, -.045, 3.2);
  mesh(new RoundedBoxGeometry(width + .3, .14, 6.7, 3, .05), tray, board, width / 2, .18, 3.2);
  mesh(new RoundedBoxGeometry(.11, .11, 3.4, 2, .04), port, board, width * .7, -.15, -1.85);
  // Caps share one draw per physical key shape, so every cap keeps a uniform rounded corner.
  const capMaterial = clay(0xffffff, { rough: .86, bump: .03, freq: .5 });
  const shapes = new Map();
  defs.forEach(def => { const key = `${def.w}x${def.h}`; if (!shapes.has(key)) shapes.set(key, []); shapes.get(key).push(def); });
  capMeshes = [];
  for (const list of shapes.values()) {
    const instanced = new THREE.InstancedMesh(capGeometry(list[0].w, list[0].h), capMaterial, list.length);
    instanced.castShadow = true; instanced.receiveShadow = true;
    instanced.instanceMatrix.setUsage(THREE.DynamicDrawUsage);
    instanced.userData.ids = list.map(def => def.id);
    board.add(instanced); capMeshes.push(instanced);
  }
  const legends = [];
  defs.forEach((def, i) => {
    const group = new THREE.Group(); group.position.set(def.x + def.w / 2, .33, def.z + def.h / 2);
    const owner = capMeshes.find(m => m.userData.ids.includes(def.id));
    const index = owner.userData.ids.indexOf(def.id);
    instancePose.position.set(group.position.x, .48, group.position.z); instancePose.scale.set(1, 1, 1); instancePose.updateMatrix();
    owner.setMatrixAt(index, instancePose.matrix); owner.setColorAt(index, new THREE.Color('#f2efe8'));
    const geo = new THREE.PlaneGeometry(Math.min(def.w - .24, 1.9), Math.min(def.h - .2, .84));
    const uv = geo.attributes.uv;
    for (let j = 0; j < uv.count; j++) uv.setXY(j, ((i % 16) + uv.getX(j)) / 16, 1 - (Math.floor(i / 16) + 1 - uv.getY(j)) / 8);
    geo.rotateX(-Math.PI / 2); geo.translate(group.position.x, .632, group.position.z); legends.push(geo);
    keys.set(def.id, { ...def, group, depth: 0, speed: 0, color: new THREE.Color('#f2efe8'), labelIndex: i, cap: owner, capIndex: index });
  });
  labelGeometry = mergeGeometries(legends); legends.forEach(g => g.dispose());
  labelGeometry.attributes.position.setUsage(THREE.DynamicDrawUsage);
  const colors = new THREE.Float32BufferAttribute(new Float32Array(labelGeometry.attributes.position.count * 3), 3);
  for (let i = 0; i < colors.count; i++) colors.setXYZ(i, restingLegend.r, restingLegend.g, restingLegend.b);
  colors.setUsage(THREE.DynamicDrawUsage); labelGeometry.setAttribute('color', colors);
  board.add(new THREE.Mesh(labelGeometry, legendMaterial));
  for (const instanced of capMeshes) {
    instanced.computeBoundingSphere(); instanced.instanceMatrix.needsUpdate = true;
    if (instanced.instanceColor) instanced.instanceColor.needsUpdate = true;
  }
  shadowsDirty = true; applyTheme(); updateStats(); goHome();
}

function drawLabels() {
  const ctx = atlas.getContext('2d'); ctx.clearRect(0, 0, 2048, 1024);
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillStyle = '#ffffff';
  for (const k of keys.values()) {
    const size = k.label.length > 5 ? 26 : k.label.length > 2 ? 36 : k.label.length > 1 ? 48 : 70;
    ctx.font = `bold ${size}px Consolas,monospace`;
    ctx.fillText(k.label, (k.labelIndex % 16) * 128 + 64, Math.floor(k.labelIndex / 16) * 128 + 64, 117);
    if (k.id === 70 || k.id === 74) { ctx.globalAlpha = .5; ctx.fillRect((k.labelIndex % 16) * 128 + 51, Math.floor(k.labelIndex / 16) * 128 + 106, 26, 3); ctx.globalAlpha = 1; }
  }
  atlasTexture.needsUpdate = true;
}

function applyTheme() {
  groundMaterial.color.set(dark ? '#262e32' : '#dfe5e2');
  matMaterial.color.set(dark ? '#3b4a58' : '#6f879c');
  deskTop.color.set(dark ? '#4a433c' : '#cbb596');
  deskEdge.color.set(dark ? '#3a342e' : '#a98f6e');
  contact.material.opacity = dark ? .5 : .34;
  drawLabels(); requestFrame();
}

function homePose() {
  const distance = Math.max(22, (compact ? 20 : 24.6) / (2 * Math.tan(THREE.MathUtils.degToRad(camera.fov / 2)) * camera.aspect) * 1.10);
  return [distance * .24 * scale, distance * .81 * scale, distance * .76 * scale + offset, 0, -.6 * scale, offset];
}
function goHome() {
  clearTimeout(idleTimer); idleTimer = 0; focused = null; target = homePose();
  viewLabel = '半俯视 · 全景'; updateStats(); requestFrame();
}
function focusKey(id, preview = false) {
  const k = keys.get(id); if (!k) return;
  focused = id;
  const x = (k.group.position.x + board.position.x) * scale, z = (k.group.position.z + board.position.z) * scale + offset;
  const distance = Math.max(8.5, 6.8 / Math.max(.5, camera.aspect)) * scale;
  target = [x + 1.2 * scale, distance * .85, z + distance * .87, x, .25 * scale, z];
  viewLabel = preview ? `${k.label} · 视角预览` : `${displayName(k)} · 按键特写`;
  updateStats(); requestFrame();
}
function armIdle() {
  clearTimeout(idleTimer); idleTimer = 0;
  if (!held.size) idleTimer = setTimeout(goHome, IDLE_MS);
}
function displayName(k) {
  if ([160, 162, 164, 91].includes(k.id)) return `左 ${k.label}`;
  if ([161, 163, 165, 92].includes(k.id)) return `右 ${k.label}`;
  if (k.id === 0xE01C) return '数字区 Enter';
  if (k.id >= 96 && k.id <= 111) return `数字区 ${k.label}`;
  return k.label;
}
function updateStats() {
  const count = [...visited].filter(id => keys.has(id)).length;
  const activeKeys = [...held].map(id => keys.get(id)).filter(Boolean);
  post({ type: 'stats', count, total: keys.size, last: lastLabel, held: activeKeys.length, view: viewLabel });
}
function receive(message) {
  if (disposed) return;
  switch (message.type) {
    case 'key': {
      const id = Number(message.key), k = keys.get(id);
      if (message.down) {
        clearTimeout(idleTimer);
        held.add(id);
        if (k) { visited.add(id); lastLabel = displayName(k); focusKey(id); }
        else { lastLabel = `扩展键 0x${id.toString(16).toUpperCase()}`; }
      } else { held.delete(id); armIdle(); }
      updateStats(); requestFrame(); break;
    }
    case 'layout': if (compact !== !!message.compact) { compact = !!message.compact; build(); } break;
    case 'theme': {
      dark = !!message.dark;
      if (/^#[\da-f]{6}$/i.test(message.accent || '')) accent.set(message.accent);
      applyTheme(); break;
    }
    case 'reset': visited.clear(); lastLabel = '等待按键'; updateStats(); goHome(); break;
    case 'panorama': goHome(); break;
  }
}
function requestFrame() { if (!disposed) invalidate(); }
function update(now) {
  if (disposed) return false;
  // A frame timestamp can precede the clock reading taken at build time, so never step backwards.
  const dt = Math.min(.05, Math.max(0, lastTick ? (now - lastTick) / 1000 : 1 / 60)); lastTick = now;
  let moving = false;
  for (let i = 0; i < pose.length; i++) {
    [pose[i], velocity[i]] = reduced ? [target[i], 0] : spring(pose[i], velocity[i], target[i], dt, 9);
    if (Math.abs(pose[i] - target[i]) > .0001 || Math.abs(velocity[i]) > .0001) moving = true;
  }
  camera.position.set(...pose.slice(0, 3)); camera.lookAt(...pose.slice(3));
  let legendsDirty = false;
  const dirtyCaps = new Set(), dirtyColors = new Set();
  for (const k of keys.values()) {
    const previousDepth = k.depth;
    const down = held.has(k.id), depth = down ? -.17 : 0;
    if (k.wasDown !== down) {
      k.wasDown = down; const ink = down ? pressedLegend : restingLegend;
      for (let i = 0; i < 4; i++) labelGeometry.attributes.color.setXYZ(k.labelIndex * 4 + i, ink.r, ink.g, ink.b);
      legendsDirty = true;
    }
    [k.depth, k.speed] = reduced ? [depth, 0] : spring(k.depth, k.speed, depth, dt, down ? 32 : 23);
    k.group.position.y = .33 + k.depth;
    if (k.depth !== previousDepth) {
      instancePose.position.set(k.group.position.x, .48 + k.depth, k.group.position.z); instancePose.scale.set(1, 1, 1); instancePose.updateMatrix();
      k.cap.setMatrixAt(k.capIndex, instancePose.matrix); dirtyCaps.add(k.cap);
      for (let i = 0; i < 4; i++) labelGeometry.attributes.position.setY(k.labelIndex * 4 + i, .632 + k.depth);
    }
    if (Math.abs(k.depth - depth) > .0001 || Math.abs(k.speed) > .0001) { moving = true; shadowsDirty = true; }
    baseColor.set(k.id === 27 ? '#f0896b' : k.label.length > 1 ? '#c9d0d6' : '#f2efe8');
    if (visited.has(k.id)) baseColor.lerp(testedTint, .68);
    pressedColor.copy(accent).lerp(pressedTint, .12);
    if (down) baseColor.copy(pressedColor);
    if (Math.abs(k.color.r - baseColor.r) + Math.abs(k.color.g - baseColor.g) + Math.abs(k.color.b - baseColor.b) > .001) {
      k.color.lerp(baseColor, reduced ? 1 : 1 - Math.exp(-dt * 18)); k.cap.setColorAt(k.capIndex, k.color); dirtyColors.add(k.cap); moving = true;
    }
  }
  for (const instanced of dirtyCaps) instanced.instanceMatrix.needsUpdate = true;
  for (const instanced of dirtyColors) instanced.instanceColor.needsUpdate = true;
  if (legendsDirty) labelGeometry.attributes.color.needsUpdate = true;
  if (shadowsDirty) { renderer.shadowMap.needsUpdate = true; shadowsDirty = false; }
  return moving;
}
function resize(width, height) {
  camera.aspect = width / Math.max(height, 1); camera.updateProjectionMatrix();
  if (focused === null) target = homePose(); else focusKey(focused); requestFrame();
}

function onPointer(e) {
  if (!active || disposed) return;
  pointer.set(e.clientX / innerWidth * 2 - 1, -e.clientY / innerHeight * 2 + 1); raycaster.setFromCamera(pointer, camera);
  scene.updateMatrixWorld(true);
  const hit = raycaster.intersectObjects(capMeshes, false)[0];
  if (hit) { focusKey(hit.object.userData.ids[hit.instanceId], true); armIdle(); }
}
renderer.domElement.addEventListener('pointerdown', onPointer);
function setActive(value) {
  active = value; held.clear(); clearTimeout(idleTimer); idleTimer = 0; lastTick = 0;
  if (value) goHome();
}
function dispose() {
  if (disposed) return; disposed = true; clearTimeout(idleTimer);
  renderer.domElement.removeEventListener('pointerdown', onPointer);
  motionQuery.removeEventListener('change', onMotion);
  const geometries = new Set(), materials = new Set();
  scene.traverse(o => { if (o.isInstancedMesh) o.dispose(); if (o.isMesh) { geometries.add(o.geometry); materials.add(o.material); } });
  geometries.forEach(g => g.dispose()); materials.forEach(m => m.dispose());
  if (!floor) { ground.geometry.dispose(); groundMaterial.dispose(); }
  atlasTexture.dispose(); keyLight.shadow.dispose();
}
build(); resize(innerWidth, innerHeight); target = homePose(); pose.splice(0, 6, ...target); update(performance.now()); lastTick = 0;
return { scene, camera, update, resize, receive, setActive, dispose,
  get targetPoint() { return new THREE.Vector3(...pose.slice(3)); },
  setLightWeight(weight) { scene.traverse(o => { if (o.isLight) { o.userData.baseIntensity ??= o.intensity; o.intensity = o.userData.baseIntensity * weight; } }); },
  getState: () => ({ floor, lighting, compact, held: [...held], visited: [...visited], focused, pose: [...pose], target: [...target], keyCount: keys.size, capDraws: capMeshes.length }) };
}
