import * as THREE from 'three';
import { FullScreenQuad } from 'three/addons/postprocessing/Pass.js';

// Anime-style ink contour, drawn in the same pass as the picture.
//
// The scene is rendered once into an off-screen target that also keeps its depth texture, and
// one full-screen triangle then inks the depth discontinuities while copying the colour out.
// The earlier version needed a second depth-only pass over every mesh, which doubled the
// geometry cost; here the contour is free apart from the composite.
//
// Depth is the only input, so nothing about the shading, shadows or see-through parts changes.
export function createInk(renderer, { ink = 0x2b3445, width = 1.35, strength = 0.92 } = {}) {
  const target = new THREE.WebGLRenderTarget(4, 4, { samples: 4, depthBuffer: true });
  target.depthTexture = new THREE.DepthTexture(4, 4);
  const material = new THREE.ShaderMaterial({
    uniforms: {
      tColor: { value: target.texture },
      tDepth: { value: target.depthTexture },
      uTexel: { value: new THREE.Vector2(1, 1) },
      uNear: { value: 0.1 },
      uFar: { value: 100 },
      uInk: { value: new THREE.Color(ink) },
      uWidth: { value: width },
      uStrength: { value: strength },
    },
    vertexShader: /* glsl */`
      varying vec2 vUv;
      void main() { vUv = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }
    `,
    fragmentShader: /* glsl */`
      uniform sampler2D tColor;
      uniform sampler2D tDepth;
      uniform vec2 uTexel;
      uniform float uNear;
      uniform float uFar;
      uniform vec3 uInk;
      uniform float uWidth;
      uniform float uStrength;
      varying vec2 vUv;
      float viewDepth(vec2 uv) {
        float d = texture2D(tDepth, uv).x;
        return uNear * uFar / (uFar - d * (uFar - uNear));
      }
      void main() {
        vec4 scene = texture2D(tColor, vUv);
        vec2 o = uTexel * uWidth;
        float d0 = viewDepth(vUv);
        // The Laplacian of view depth vanishes across any flat surface, however steeply it is
        // seen, and spikes only where one form passes in front of another.
        float lap = viewDepth(vUv - vec2(o.x, 0.0)) + viewDepth(vUv + vec2(o.x, 0.0))
                  + viewDepth(vUv - vec2(0.0, o.y)) + viewDepth(vUv + vec2(0.0, o.y)) - 4.0 * d0;
        float edge = smoothstep(0.004, 0.018, abs(lap) / d0) * uStrength;
        // The target holds premultiplied colour; un-premultiply so the ink and the output
        // transform both work on straight colour, then put the alpha back.
        vec3 straight = scene.a > 0.0001 ? scene.rgb / scene.a : vec3(0.0);
        float alpha = mix(scene.a, 1.0, edge);
        gl_FragColor = vec4(mix(straight, uInk, edge), alpha);
        #include <colorspace_fragment>
        gl_FragColor.rgb *= alpha;
      }
    `,
    depthTest: false,
    depthWrite: false,
    transparent: false,
    toneMapped: false,
  });
  const quad = new FullScreenQuad(material);
  const size = new THREE.Vector2();
  const info = { calls: 0, triangles: 0 };

  return {
    // Renders `scene` and inks it in one pass. Returns the draw statistics of the scene itself.
    render(scene, camera) {
      renderer.getDrawingBufferSize(size);
      if (target.width !== size.x || target.height !== size.y) {
        target.setSize(size.x, size.y);
        material.uniforms.uTexel.value.set(1 / size.x, 1 / size.y);
      }
      material.uniforms.uNear.value = camera.near;
      material.uniforms.uFar.value = camera.far;
      renderer.setRenderTarget(target);
      renderer.render(scene, camera);
      renderer.setRenderTarget(null);
      info.calls = renderer.info.render.calls;
      info.triangles = renderer.info.render.triangles;
      quad.render(renderer);
      return info;
    },
    // Multisampling is by far the largest cost on slow or software renderers, so the caller can
    // drop it once it measures a frame rate the scene cannot hold.
    setSamples(value) {
      if (target.samples === value) return;
      target.samples = value;
      target.dispose();
    },
    get samples() { return target.samples; },
    setInk(color) { material.uniforms.uInk.value.set(color); },
    setStrength(value) { material.uniforms.uStrength.value = value; },
    get strength() { return material.uniforms.uStrength.value; },
    dispose() { target.depthTexture.dispose(); target.dispose(); material.dispose(); quad.dispose(); },
  };
}
