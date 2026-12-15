# Hardware scene

`scene.js` authors the laptop and desktop meshes, opening/boot animation, fan rotation,
OrbitControls interaction and projected component anchors. Every model is procedural: no
downloaded assets and no network requests. Three.js 0.187.0 is MIT licensed (see
THREE-LICENSE.txt). The checked-in `scene.bundle.js` lets normal .NET builds run without
Node.js.

## Look

The scene is drawn as cel-shaded line art:

- `toon.js` is the shared surface library. Every material is a `MeshToonMaterial` on one
  four-step ramp, so a fragment costs a single texture fetch. `toonify(root)` converts any
  independently authored lit material to that ramp.
- `outline.js` inks the contour. The scene is rendered once into an off-screen target that
  keeps its depth texture, and one full-screen triangle inks the depth discontinuities while
  copying the colour out, so the contour costs no extra geometry pass.
- Lighting is one key light with a crisp cast shadow, a flat ambient floor and a weak fill.
  There is no environment map and no tone mapping, so the palette stays flat and clean.
- `surround.js` adds the stage: a soft floor glow, a contact shadow, a shadow-catching plane,
  floating pebbles and drifting dust. It is event driven and stops requesting frames once it
  settles.

## Performance

- The shadow map is refreshed only when casters actually move (a rebuild, the lid, the
  keyboard pull-back, a fade or a part close-up), not on every frame.
- Idle fans and the stress loop are capped at 24 fps while inspecting and 30 fps on the
  hardware page. Only the drawing is throttled; motion is still integrated every frame, so a
  drag or a camera spring never loses a step.
- `batchDeep` folds every static mesh under the model into one mesh per material, across
  nested groups, skipping rotors, the lid and the screen.
- Quality adapts: if two consecutive 1.2 s windows average under ~30 fps, multisampling is
  dropped and the pixel ratio falls to 1, once, for good. `hardwareSceneState().render` reports
  the current `samples`.

## Geometry

The computer and parts are illustrative. `geometry.js` batches fixed meshes by material
within each rigid group. This keeps the keyboard legends, case details and swept fan
blades cheap to draw without flattening the lid or rotor motion. The hardware anchors
stay attached to their corresponding model groups.

The chassis and procedural parts use bevelled profiles, open connector bores and
cutouts. Desktop intake fans keep the original rotor and trail animation; their
frames open into the chassis, behind a lightly tinted dust screen.

`components.js` builds every component (CPU, memory, storage, GPU, board, NPU, screen) in the
same toon language as the computer. `desktop-interior.js` models the installed parts
separately from the component viewer. It uses one procedural PCB artwork texture for
silkscreen, vias and traces; relief parts, cooler fins, fan frames, cables and drive sleds
are geometry. Separate pivots let the rear, cooler, GPU and power supply fans spin in the
same frame loop; reduced motion keeps the added rotors still.

`desktop-mouse.js` builds the mouse with its click buttons and charging port facing
the monitor. `monitor-back.js` shares the display's rear housing, vents and ports
between the desktop scene and the component viewer.

To rebuild the bundle, install dependencies in a directory **outside Assets** (so they
are not copied into app output):

```powershell
npm install --prefix "$env:TEMP/tuba-hardware-scene-build" three@0.187.0 esbuild@0.28.2
node TubaWinUi3.WinUI3/Assets/HardwareScene/build.mjs "$env:TEMP/tuba-hardware-scene-build"
```

The native page constructs the renderer only for diagram mode. Classic mode never
creates a WebView2. Switching back disposes the control. Only explicit screenshot
sharing captures a PNG; interaction renders directly with WebGL.

Quick device check reuses this scene with `inspection: true`. Its `inspectionFocus`
message (`label`, or `null` for the panorama) moves only the camera and its target
over the same laptop/desktop. It never extracts parts.
Retargeting starts from the current camera pose, including during a transition;
dragging cancels that transition. During stress tests, the original screen gets a
dynamic canvas texture with the existing runner's telemetry. Warm light and rising
heat ribbons use at most 24 scene frames/second (4 with reduced motion); the screen
texture updates at 4 Hz. Stopping restores the screen texture and studio lighting.
Desktop fans ease from 4 to 28 radians/second while stress is active, with faint
trailing blade poses to keep the speed change visible at 24 fps; stopping eases
back to idle. Reduced motion disables fan rotation and rising heat ribbons.

The keyboard step expands the native viewport while pulling the camera back
into the shared `KeyboardTest/scene-controller.js` scene on the same WebGL canvas.
The pullback takes 1.1 seconds and starts alongside the 450ms viewport expansion.
The original computer fades independently over a gentler timeline, without delaying
keyboard arrival. The keyboard scene omits its large colored floor, so the native page
background remains visible throughout.
The screen step prewarms keyboard shaders, textures, buffers and shadows offscreen.
Native resize animation holds one drawing buffer, and static keyboard shadows are
only updated when key travel changes. Caps are instanced and legends are batched.
The native page owns one physical-input hook and creates the original 2D control
only after scene/keyboard initialization fails (including timeout or context loss).
Laptop legends use per-cap coordinates and atlas UVs instead of a stretched overlay.
Both hardware and inspection pages read the current local Windows wallpaper through
`DesktopWallpaperService`, preserving its aspect ratio with a 2048px size cap; an
unreadable image falls back to the generated screen background.

Finishing inspection retains the WebView, computer and current stress report.
The native completion layout puts the scene beneath the summary; `inspectionComplete`
restores full computer opacity and smoothly frames the panorama for its new size.
`completion.js` draws one finite confetti burst (ribbons, streamers and glitter) with a
subtle settling ring, then drops all particles and sleeps. Reduced motion skips it.
Returning to review keeps the same stress control/report; only an explicit new
inspection resets that session.
