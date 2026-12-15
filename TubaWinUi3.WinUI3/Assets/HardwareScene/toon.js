import * as THREE from 'three';

// One cel-shaded surface for every model in the app: flat pigment, a hard terminator and no
// image-based light. The previous clay shader evaluated three octaves of 3D noise plus a
// derivative-based normal perturbation on every fragment; a toon ramp is a single texture
// fetch, which is what makes the scene cheap enough to animate smoothly.
let ramp = null;
function rampTexture() {
  if (ramp) return ramp;
  // coord = dotNL * 0.5 + 0.5, so four texels give shade / shade / half tone / lit.
  const data = new Uint8Array([28, 28, 138, 255]);
  ramp = new THREE.DataTexture(data, 4, 1, THREE.RedFormat);
  ramp.minFilter = ramp.magFilter = THREE.NearestFilter;
  ramp.generateMipmaps = false;
  ramp.needsUpdate = true;
  return ramp;
}

const SUPPORTED = material => !!material && (material.isMeshStandardMaterial || material.isMeshPhysicalMaterial || material.isMeshLambertMaterial || material.isMeshPhongMaterial);
const UNLIT = material => material.isMeshBasicMaterial || material.isLineBasicMaterial || material.isPointsMaterial || material.isShaderMaterial || material.isMeshToonMaterial;

// A fresh cel-shaded material. `emissive` keeps the few glowing accents (LED rings, light bars).
export function toonMaterial(color = 0xf2efe8, options = {}) {
  return new THREE.MeshToonMaterial({
    color,
    gradientMap: rampTexture(),
    emissive: options.emissive ?? 0x000000,
    emissiveIntensity: options.emissiveIntensity ?? (options.emissive === undefined ? 0 : 1),
    map: options.map ?? null,
    side: options.side ?? THREE.FrontSide,
    transparent: options.transparent ?? false,
    opacity: options.opacity ?? 1,
  });
}

// Converts every lit material under `root` to the shared toon ramp in one pass, so
// independently authored models (computer, interior, components, keyboard) read as one drawing.
export function toonify(root, options = {}) {
  const { keep = () => false } = options;
  const converted = new Map();
  const convert = material => {
    if (!material || material.userData.toon || UNLIT(material) || keep(material)) return material;
    // Tinted glass and other see-through shells keep their own look.
    if (material.transparent && material.opacity < 0.6) return material;
    const target = new THREE.MeshToonMaterial({
      color: material.color ?? 0xffffff,
      gradientMap: rampTexture(),
      map: material.map ?? null,
      emissive: material.emissive ?? 0x000000,
      emissiveIntensity: material.emissiveIntensity ?? 1,
      side: material.side ?? THREE.FrontSide,
      vertexColors: material.vertexColors ?? false,
      transparent: material.transparent ?? false,
      opacity: material.opacity ?? 1,
      depthWrite: material.depthWrite,
      depthTest: material.depthTest,
      alphaTest: material.alphaTest,
    });
    target.userData = { ...material.userData, toon: true };
    return target;
  };
  root.traverse(node => {
    if (!node.isMesh) return;
    const swap = material => {
      if (!converted.has(material)) converted.set(material, convert(material));
      return converted.get(material);
    };
    node.material = Array.isArray(node.material) ? node.material.map(swap) : swap(node.material);
  });
  return converted;
}

const DEFAULT_STOPS = [[0, 1], [0.45, 0.62], [0.8, 0.14], [1, 0]];
let blobTexture = null;
// Soft radial falloff used for contact shadows, ground glow and floating dust.
export function softBlobTexture(stops) {
  if (!stops && blobTexture) return blobTexture;
  const canvas = document.createElement('canvas');
  canvas.width = canvas.height = 256;
  const context = canvas.getContext('2d');
  const gradient = context.createRadialGradient(128, 128, 0, 128, 128, 128);
  for (const [offset, alpha] of stops || DEFAULT_STOPS) gradient.addColorStop(offset, `rgba(255,255,255,${alpha})`);
  context.fillStyle = gradient;
  context.fillRect(0, 0, 256, 256);
  const texture = new THREE.CanvasTexture(canvas);
  texture.colorSpace = THREE.SRGBColorSpace;
  if (!stops) blobTexture = texture;
  return texture;
}

export function softDisc(width, depth, color, opacity, stops) {
  const mesh = new THREE.Mesh(
    new THREE.PlaneGeometry(width, depth),
    new THREE.MeshBasicMaterial({ map: softBlobTexture(stops), color, transparent: true, opacity, depthWrite: false, toneMapped: false })
  );
  mesh.rotation.x = -Math.PI / 2;
  mesh.renderOrder = -1;
  return mesh;
}

// Critically damped spring with retained velocity, shared by camera and part motion.
export function springVector(value, velocity, target, dt, omega) {
  const decay = Math.exp(-omega * dt);
  const ox = value.x - target.x, oy = value.y - target.y, oz = value.z - target.z;
  const jx = velocity.x + omega * ox, jy = velocity.y + omega * oy, jz = velocity.z + omega * oz;
  value.set(target.x + (ox + jx * dt) * decay, target.y + (oy + jy * dt) * decay, target.z + (oz + jz * dt) * decay);
  velocity.set((velocity.x - omega * jx * dt) * decay, (velocity.y - omega * jy * dt) * decay, (velocity.z - omega * jz * dt) * decay);
}
