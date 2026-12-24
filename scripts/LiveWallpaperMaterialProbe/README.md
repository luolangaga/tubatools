# 可选液态玻璃（真实折射） / Live wallpaper refraction validation

## 使用方法

- 桌面单卡右键 → **自定义 → 材质 → 液态玻璃（真实折射）**（新模式值 5）。全局可从「我的电脑」的自定义材质选择同样模式。旧液态玻璃仍为 4，默认材质保持原值。
- 点击「查找壁纸窗口」，手动选择确切的 Wallpaper Engine 壁纸子窗口（进程、分辨率与显示位置），选择默认 **10 次/秒**或可选 **15 次/秒**，点击「确认选择并开启」。只改材质、不确认来源时不启动 helper；持久化的是材质编号，不是 HWND 或授权。
- 来源在本次会话内共享给所有符合条件的桌面卡片。点击「停止采集」立即停止，并清除旧射线；改回原液态玻璃亦不会采集。源关闭、销毁、重新创建、尺寸/身份改变时必须重新查找确认。没有找到兼容窗口、系统不允许、卡片隐藏、遮挡或几何不可靠时保持原有透明外观。**不**使用 WorkerW / Progman / 显示器作为替代采集源。
- 真正的折射仅作用于窄边，实际背景本身一直透过中心。动态采样是低频（并非保证背景采样60fps）；界面动画独立。应用内自有图像仍使用原有 GPU 图像折射，不需要外部采集。

## Privacy and lifecycle

The only production source is an explicitly confirmed `wallpaper64`/`wallpaper32` layered `WPEVideoWallpaper` child of Explorer WorkerW. Source discovery reads process/window class and geometry metadata, not titles, images or wallpaper paths. Source HWND, PID, creation time, class, layered/child state, parent identity and physical area are checked before and after each acquisition. Host and helper independently subscribe to source `EVENT_OBJECT_DESTROY`; a matching reused handle/class/PID cannot silently resurrect the session. Desktop icon obstruction reads only bounded UIA rectangle/offscreen metadata, and ordinary intersecting windows and siblings fail closed. Center remains unpainted. A selected HWND/PID never restores directly. The current revision remembers only a provider authorization and resolves a fresh uniquely matching source at startup when an eligible mode-5 card becomes visible.

The helper is a separate hidden invocation of the same executable, intercepted before WinUI startup, elevation, single-instance or user UI services. It requires redirected anonymous pipes, direct live parent PID, matching image path and parent creation time, and a random per-session 128-bit action token. It is in an owned kill-on-close Job. It alone performs synchronous PrintWindow into a D3D11 GDI-compatible GPU texture, then GPU CopyResource into a keyed-mutex NT-shared texture. The parent explicitly duplicates the handle only after validated HELLO, preventing an orphaned pre-duplicated handle on cancelled startup. No production GPU/CPU pixel readback, file output or upload; no monitor/WorkerW capture, no capture-protection modification, no injection. The UI never blocks on PrintWindow or waits for a busy GPU mutex. A single bounded request and shared helper serves all eligible cards; an epoch cancels stale frames before publication. No eligible consumer means stop scheduling, transparent fallback, release surfaces, and stop the private helper. An already-synchronous call may need to drain or its own helper be terminated; it cannot publish an obsolete frame. Source-identification notifications remain metadata only so destruction cannot be missed while hidden.

## Controlled real-machine proof

Use only the native pattern fixture here: two independent processes, actual D3D11 hardware layered child, exact 2880×1800 source, source-parent owns the synthetic background and the WinUI child cards. The `LIVE_WALLPAPER_PROBE` symbol and synthetic executable class path are limited to this test project, not the production artifact. The test uses the actual source chooser, explicit confirm/stop button, native WinUI card composition brush, source identity and shared GPU service. The fixture's HWND source is selected by its exact own launched PID; it never selects a real Wallpaper Engine entry. Source metadata can be discovered without image access. `PrintWindow` evidence is from this own parent containing only its synthetic pattern and the own WinUI card.

From a Visual Studio 18 C++ developer prompt (or the local helper script), build the synthetic source and the WinUI fixture:

```powershell
cd scripts/LiveWallpaperMaterialProbe
.\build-source.cmd
cd ../..
dotnet build scripts/LiveWallpaperMaterialProbe/LiveWallpaperMaterialProbe.csproj -c Release -p:Platform=x64 -r win-x64
$proof='D:\TubaBuild\LiveWallpaperMaterialOwnProof'
& scripts/LiveWallpaperMaterialProbe/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64/Tuba.LiveWallpaperMaterialProbe.exe $proof
```

The `material.log` must end in `OK` and the process must exit 0. Test-only source replacement and injected destroy-notification exercise the real epoch even when metadata stays valid. `actual-card-live.png` and `actual-card-clear.png` are direct captures of the isolated synthetic parent, not desktop screenshots or mockups.

Final run on the 192-DPI notebook (actual WinUI card `Scale=2`): 21 painted edge frames in ~2.4s (8.70 samples/s at the 10-target), 289 compositor callbacks with P95 8.96ms, zero callbacks >16.67ms during that interval. Host CPU in entire test was 213.55ms/s; isolated helper CPU 148.83ms/s (0.149 logical core); not a whole-app or GPU utilization measurement. Frozen same-frame actual composed screenshots change **13,496 edge pixels** and zero central pixels (earlier run 13,751/0). The historical run showed refraction but also overly saturated artificial spectral separation. The updated neutral shader (below) replaces that colour treatment while maintaining spatial displacement and an unchanged center. Two simultaneously visible real WinUI cards share one helper PID. Hiding one leaves the other updating; hiding both stops. Drag clears stale source alignment once, settles and recaptures. Hiding during an actual request in-flight schedules zero new requests or publications; old helper drains and no stale frame draws. Source child destroy/recreate within the same process/thread requires explicit new confirmation even for matching metadata; source exit/replacement and old material 4 reselect also pass. The previous old mode full optical fixture passes, including 120-second adaptive text and owned-image scroll with zero white fallback.

The direct shared GPU bridge itself was separately tested on 2880×1800 synthetic GPU source, 12/12 dynamic samples with distinct crop hashes, 36.4–57.2ms request latency. Underlying public PrintWindow GPU target feasibility was separately verified at ~52ms P95 without app CPU DIB, so do not claim the capture path achieves 60fps. Actual WPE renderer compatibility, mixed-monitor external occlusion, arbitrary live wallpaper providers, and real end-to-end display FPS are not proven by the controlled fixture. The user must explicitly select their actual wallpaper window to test in their environment. No desktop wallpaper was changed or real source pixels sampled during development.

## Neutral source colour and pointer diffusion revision

The same GPU child now supplies a frozen grey stripe/check scene and an independent, natural-colour palette (skin/earth/green/blue and high-contrast structural lines); no private wallpaper or screen content is used. Actual composited A/B snapshots are `actual-card-gray-live.png` vs `actual-card-gray-clear.png`, `actual-card-natural-live.png` vs `actual-card-natural-clear.png`, and the original stripe pair. The revised neutral shader's first strict live run showed 7,769 grey-edge displacement pixels with zero centre differences and zero RGB channel spread anywhere in the card, and 12,524 natural-palette edge differences / centre 0. No green/magenta slabs.

Pointer-proof snapshots exercise the same production pointer diffuser entry/update/press/exit methods on the real card/Composition graph, without moving the user's physical pointer; hence these are compositor/handler-path validation rather than physical mouse-device UI tests. The first strict mode-5 run showed hover 9,189 locally changed pixels (maximum per-channel difference 15/255), press 18,143 (22/255), and pixel-exact restoration after leave. No grayscale colour creation. Continuous movement did not change the actual capture frequency (9.17 requests/s both idle and moving); pointer-run compositor callback P95 8.65ms. Overall new mode frame submission 9.11/s, callbacks P95 8.78ms, no callback over 16.67ms for that 2.4s interval. These are controlled callback/worker observations, not a claim of physical display FPS. The test also covers mode 4 as a no-capture pointer path and clears the diffuser when a card is hidden.
## Stable stationary refraction, reference-style cursor optics and remembered source

**新版操作：** 第一次选择“液态玻璃（真实折射）”并确认指定 Wallpaper Engine 视频壁纸源。旧版没有保存授权，需要在新版确认一次；此后同一已验证提供者唯一匹配时自动恢复，无需每次启动重设。默认 10fps，常规界面不再显示频率选项；仅需要时查找/更改来源。显式“停止并清除授权”撤销以后启动的自动恢复。没有有效/唯一匹配时，保留透明材质并提示重新选择；不自动抓屏、不选择其他窗口。

The persistent consent records only provider type, canonical renderer executable path and verified leaf-certificate SHA256 (or exact executable SHA256 when trust cannot be established offline). No HWND/PID/start time/desktop bounds/media name/pixels. A dedicated atomic no-backup file prevents a stale settings .bak from resurrecting revoked consent. Auto discovery is lazy and bounded, only when a Native WinUI mode-5 client is potentially visible. It resolves current source with the existing strict class, layered child, Explorer parent and current identity validation, matches a unique stable provider, and then runs the ordinary scene/icon/occlusion checks; no arbitrary desktop source. Existing unauthorised or ambiguous providers require manual confirmation. Source loss in the running instance still clears the active session; the retained verified provider may be resolved again on the next launch. An unsupported or changed binary may require reconfirmation. See the fresh-process probe in `scripts/LiveWallpaperRememberProbe`.

The earlier implementation could enter WaitingVisible after ~22 seconds of a stationary dynamic scene. It also revoked the source on a temporary gap while the shell creates its icon view (actual synthetic reproduction: selected source still identical, direct icon metadata returned zero icons, geometry/hit and occlusion checks valid, but status SourceChanged). The current policy distinguishes source identity revocation from a temporarily incomplete/hidden scene; fail transparent until it is validated; only a few metadata retries when visible. Normal focus/selection notifications on the icon list don't invalidate geometry. Geometry events invalidate a versioned icon map; no stale map can be used across async refresh. A transparent centre can hit the already verified exact wallpaper or blank icon plane; no unrelated window is accepted and top-level/ancestor/sibling occlusion remains fail-closed. A transient transport/GPU fault stops the helper, clears the ray, and retries only the exact still-valid selected source with bounded backoff. A destroyed/replaced HWND, changed geometry/plane or explicit Stop still invalidates the active identity. No polling or captures when hidden.

Measured pre-integration 120-second controlled hardware soak, own native 2880x1800 GPU child plus real WinUI card at 192 DPI: dynamic source frame 403→7391 in 60.1s, accepted/painted 547 (9.10 requests/s), nine independent rim pixel changes (9,820–24,047 per comparison), zero missing-ray observations in 386. Frozen grayscale source frame 7426→7426 in 60.1s, accepted/painted 547 (9.12/s), zero missing-ray observations in 388; same helper PID across both, before/after static composed image pixel-exact. An actual separate own top-level cover stopped all requests/publications and removal resumed through window events with no mouse movement. Intentionally ending only the fixture-owned helper recreated one helper and preserved the same confirmed source. The temporary icon creation gap and high-frequency selection notifications use the real WinEvent path.

Inspired by the exact reference `https://github.com/Millennium-Science-Technology-R-D-Inst/WinUI.Composition.Hlsl` commit `c579becbb7fb06330d598f9dde06fd7d50ea8b0c`, copyright 2026 hoshiizumiya (MIT license shipped alongside other glass assets). The reference's rounded-SDF/radial pointer field, local offset, velocity and directional rim light are adapted using public retained Composition; no private ABI/hook/injection, no SDK downgrade. A separate four-input-compatible graph reuses the existing rendered ray with cursor-local magnification and smooth radial falloff. Position zoom persists while stationary and finite velocity offset decays after 145ms; entry/press/leave adjust finite composition keyframes. The independent static rim ray remains active. Old external mode4 has no authorized desktop ray, so only local rim light is applied, never a simulated centre distortion or white fill. A pointer action never creates a new capture, reads pixels or forces the source update rate higher. Reduced-motion settings suppress animations; invisible widgets release/reset state. This is a public-Composition approximation to the reference optics, not execution of its custom/private ABI shader.

Actual controlled mode-5 fixture: hover 9,355 changed pixels including 4,423 lighter and 4,032 darker (real optical displacement); press 20,820; independently sampled stationary hover pixel difference 0, velocity transient to settled difference 16,534, leave restores all pixels exactly. Greyscale remains neutral. The independent rim still changes 7,769 pixels / idle centre 0 versus clear. Measured capture 9.17/s idle and 9.06/s moving, compositor callback P95 9.12ms (not a physical FPS promise). Mode4 has 897/1,563 hover/press rim-only pixels and zero capture. The fixture drives the production pointer-handler methods on real WinUI compositor state; physical-device input and real WPE provider contents are not sampled. Evidence in `pointer-mode5-idle.png`, `pointer-mode5-hover.png`, `pointer-mode5-press.png`.

Reproduce long stationary tests with the same isolated source + WinUI executable:

```powershell
& scripts/LiveWallpaperMaterialProbe/bin/x64/Release/net10.0-windows10.0.26100.0/win-x64/Tuba.LiveWallpaperMaterialProbe.exe D:\TubaBuild\StationaryProof --stationary-only --long
```

It exercises dynamic source frame IDs versus accepted capture IDs and actual rim pixels, then frozen grayscale, source temporarily hidden/visible, complete occlusion, and fixture-owned helper failure. The normal fixture path also checks actual local pointer offset, drift decay, old mode4, two-card sharing, drag settle, in-flight hide, source replacement and explicit revocation. All input pixels are synthetic and the only snapshotted parent is the one the test created.
## Optional end-to-end source-age and performance latency probe

Run the Release probe with an isolated new output directory and `--latency`.
Only the synthetic HWND created by this probe is captured. Pattern 3 writes two RGB24
8x8 blocks in the self-owned GPU back-buffer before Present: GetTickCount64 modulo
2^24 milliseconds and a monotonically increasing frame ID. The probe-only callback
samples that marker from the acquired shared texture after issuing the WinUI draw
commands; normal performance phases disable marker readback. The capture host logs
GetDC, PrintWindow+GDI flush, ReleaseDC+source validation and CopyAndFlush timings
only under LIVE_WALLPAPER_PROBE. No production capture code reads pixels back.

The following results were obtained on the development machine, 2880x1800 source,
192-DPI WinUI test cards, fixed 10fps configured source. This is the actual dedicated
capture helper/shared texture/WinUI lens renderer; synthetic source is not a claim
about arbitrary third-party wallpaper providers or physical display scan-out.

| Scenario | Published/s | Source age P50/P95 (ms) | Draw P95 (ms) | Callback >16.67 ms | UI/helper CPU ms/s |
|---|---:|---:|---:|---:|---:|
| Single high motion, marker readback | 8.97 | 47/62 | .93 | 7/592 | 168.2/162.0 |
| Single high motion, no readback | 9.11 | n/a | .69 | 7/945 | 93.6/128.8 |
| Single pointer motion, no readback | 8.74 | n/a | .57 | 17/698 | 208.8/113.4 |
| Frozen marker | 9.33 | 1734/3047 (source did not advance) | .51 | 5/353 | 109.3/119.7 |
| Two separate HWND cards, no readback | 8.99 | n/a | .62 | 0/719 | 101.4/119.6 |

269 helper captures: GetDC P50/P95 .179/.372 ms, PrintWindow+GDI flush
41.624/49.724 ms (max 107.553 ms), ReleaseDC+identity .422/1.249 ms,
CopyAndFlush .158/.494 ms. 45/45 unique moving marker IDs; frozen marker 1/28
unique. Two cards shared the same helper, with 54 draws each. The independent
PrintWindow image of our own parent changed at 7786 edge pixels over ~127ms,
not evidence of physical display scan-out. During drag, the old lens was cleared;
the first new valid lens after settling took 741ms. Full logs are written locally
to the chosen output directory only. User desktop, wallpaper, and other windows are
never read for this test.



## Expanded desktop fan system blur probe

Run the Release executable with a fresh proof directory and `--expanded-blur`.
The probe creates its own GPU stripe background and a separate top-level WinUI host
with two rounded faces, using the same native StackFaceRegion clipping routine as
the expanded desktop fan. It binds the production system host-backdrop brush
through Windows.UI.Composition (Windows 11), not a captured background or a
fixed tint. There is no additional capture helper, polling, or texture readback.

The initial test passed: actual system backdrop binding, 1163 pure-yellow
foreground text pixels in a PrintWindow capture of the probe-owned foreground
HWND, 241 composition callbacks over 2 seconds with none exceeding 16.67ms, and
clear backdrop restoration plus resource disposal before hiding. The attribute
setter succeeded; DwmGetWindowAttribute(17) returns unsupported for this setter
attribute, so its return is not used to claim visual correctness. PrintWindow of
the foreground excludes the external DWM backdrop; **no external background
pixel-level blur or physical scan-out claim is made.**

The production backdrop is only enabled after the native fan's exact rounded
face union has been successfully installed, for a fully liquid-glass fan.
It fades in briefly on the compositor and clears before paging, close, tear or
rehost, including before the native rectangular paging hit-region is installed.
Normal compact cards, mixed-material fans, single detail windows, and dashboard
cards remain unchanged. Unsupported systems, accessibility effects disabled,
or composite creation failure retain the existing transparent backdrop.


## Optimized merged latency recheck (same synthetic source and measurement)

| Metric | Baseline | After warm drag, bounded age and eligibility reuse |
|---|---:|---:|
| Drag settle to first valid edge (ms) | 740.8 | 89.0 |
| Moving source generation to GPU draw submission, P95 (ms) | 62 | 47 |
| Single high-motion draw P95 (ms) | .69 | .49 |
| Pointer motion draw P95 (ms) | .57 | .37 |
| Pointer-motion composition callback P95 (ms) | 13.19 | 8.97 |
| Pointer-motion capture-to-accept P95 (ms) | 110 | 47 |
| Callbacks over 16.67 ms, all five timed phases | 36/3307 | 0/3267 |
| Single high-motion published frames/s | 9.11 | 9.12 |
| Eligibility passes per valid published frame | 3 | about 2 |

The helper remained the same PID during the 465ms drag; zero requests or frames
were published while geometry was moving. In the warm visible settle path the old
ray was already unbound, and the newly aligned frame arrived in 89ms. No stale
frames were published. Frozen-source pixel identity is intentional, not stale
capture. Two separate cards shared one helper and each rendered 56 frames.
CPU depends on source/driver: in the pointer motion trial, host/helper CPU was
208.8/113.4 -> 221.6/110.8 ms/s, including the restored soft pointer light; do not
claim a universal CPU reduction. The moving source still uses a 10fps requested
capture cadence (~9fps measured), while native transparency and the compositor
pointer expression are independent. This is not display scan-out measurement,
and the actual user wallpaper has not been captured or tested.

The merged expanded-blur fixture also completed successfully: 242 composition
callbacks over 2s (0 >16.67ms), no source helper, 1163 sharp foreground text
pixels, and cleanup on hide. Captured foreground does not prove desktop blur.
