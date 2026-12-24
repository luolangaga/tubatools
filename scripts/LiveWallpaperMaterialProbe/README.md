# 可选液态玻璃（真实折射） / Live wallpaper refraction validation

## 使用方法

- 桌面单卡右键 → **自定义 → 材质 → 液态玻璃（真实折射）**（新模式值 5）。全局可从「我的电脑」的自定义材质选择同样模式。旧液态玻璃仍为 4，默认材质保持原值。
- 点击「查找壁纸窗口」，手动选择确切的 Wallpaper Engine 壁纸子窗口（进程、分辨率与显示位置），选择默认 **10 次/秒**或可选 **15 次/秒**，点击「确认选择并开启」。只改材质、不确认来源时不启动 helper；持久化的是材质编号，不是 HWND 或授权。
- 来源在本次会话内共享给所有符合条件的桌面卡片。点击「停止采集」立即停止，并清除旧射线；改回原液态玻璃亦不会采集。源关闭、销毁、重新创建、尺寸/身份改变时必须重新查找确认。没有找到兼容窗口、系统不允许、卡片隐藏、遮挡或几何不可靠时保持原有透明外观。**不**使用 WorkerW / Progman / 显示器作为替代采集源。
- 真正的折射仅作用于窄边，实际背景本身一直透过中心。动态采样是低频（并非保证背景采样60fps）；界面动画独立。应用内自有图像仍使用原有 GPU 图像折射，不需要外部采集。

## Privacy and lifecycle

The only production source is an explicitly confirmed `wallpaper64`/`wallpaper32` layered `WPEVideoWallpaper` child of Explorer WorkerW. Source discovery reads process/window class and geometry metadata, not titles, images or wallpaper paths. Source HWND, PID, creation time, class, layered/child state, parent identity and physical area are checked before and after each acquisition. Host and helper independently subscribe to source `EVENT_OBJECT_DESTROY`; a matching reused handle/class/PID cannot silently resurrect the session. Desktop icon obstruction reads only bounded UIA rectangle/offscreen metadata, and ordinary intersecting windows and siblings fail closed. Center remains unpainted. Source selection never restores automatically on startup.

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