# Liquid Glass：模式与实机验证

在「我的电脑」的自定义外观中选 **液态玻璃**，或在单张卡片的自定义对话框中选择。全局默认仍是 Mica，单卡默认为跟随全局；原有材质和配置编号不变。

材质用 Windows Composition/Win2D 实现，是对 Apple Liquid Glass 视觉行为的 Windows 实现，并非 AppKit，也没有宣称与 macOS 实机逐像素一致。复刻的是清晰中心、圆角边缘的折射、高光和阴影、按压/指针响应，以及对背景明暗的适配。[Apple 的设计说明](https://developer.apple.com/videos/play/wwdc2025/219/)。

| 场景 | 像素来源与限制 |
| --- | --- |
| 面板上配置了背景图片 | 从独立、非循环的背景视觉平面取样；折射只作用于镜缘。文字、图标和镜片中心不扭曲。 |
| 固定到资源管理器桌面的小组件 | 独立的透明高光合成层，镜片中心 alpha=0，无整面色调或白雾；实际壁纸透过 HWND，由系统实时合成。不会读取静态壁纸取代它，也不会尝试识别或暂停动态壁纸。 |
| 置于其他应用上方的独立详情窗/无自有图像 | 独立详情窗和固定卡片使用同一无色调的透明光学边缘，保持后方内容实时更新。Windows 不允许把任意系统 backdrop 当作位移纹理；不会假装后方是壁纸，也不会抓取或录制桌面。 |
| 高对比度、关闭系统透明效果、合成不可用 | 使用系统背景/深浅色实体回退，不加统一白描边。 |

光学管线只用四个输入：实景、可变换的自有纹理、九宫格边缘遮罩与薄层反光。没有整面 Tint 色调层；用户的材质不透明度设置只影响边缘光照及自有背景折射强度。光照和几何参数只在相关输入/尺寸变动时更新；静止材质没有逐帧 CPU 定时器。面板自有背景的缩略亮度采样在后台，拖拽时暂停明暗主题切换。外部实时模式只有一个高光纹理输入，不创建光学位移管线，也没有壁纸读取、亮度分析或跟随 HWND 移动的坐标更新。笔记本省电、RDP、系统设置、刷新率会影响最终视觉和帧率。

## 复现

Windows 交互式会话、启用透明效果。运行：

```powershell
dotnet run -c Release --project scripts/LiquidGlassProbe/LiquidGlassProbe.csproj
```

它运行独立测试应用，不启动正式工具箱。只捕获自己带确定标题的、不透明的合成图案窗口，检查进程 ID 和尺寸，文件写入日志中显示的临时目录。将有位移和无位移的实际图像相比：边缘应变化，中心和卡片外不变化；按压的高光应变化。界面回调间隔不等于物理显示帧时间。

本次 96 DPI 的 WinUI 测试中，位移影响的 6,307 个像素均位于边缘，20,976 个中心样本和 12,675 个卡外样本无变化；外沿高对比线的最佳相关位移为 4 px。仅有光学折射证明适用于自有背景；对于外部实时模式，测试透明图层实际 alpha、下方 GPU 色彩持续变化以及 native SetWindowPos 连续移动。没有对用户的第三方动态壁纸应用进行检测或截图。不透明的系统材质仅作为关闭透明效果、高对比度或合成器无法运行时的可读性降级；在支持透明的正常状态下，连接前的回退颜色也是透明的。

本轮动态夹具（96 DPI，120 Hz WinUI 渲染回调，隔离自有窗口）在固定玻璃下更换红/蓝背景、连续 GPU 颜色动画和 241 次原生移动后仍可透视；P95 8.93 ms、最大 12.46 ms，未超过 16.7 ms。实际桌面多进程/多卡片在负载下的刷新率不能由此保证。

修复白雾后：深／浅两种主题的红、蓝、近黑、近白底图共八组，每组 20,976 个中心像素均与底图完全相同；原始 alpha 0/255。每组边缘仍有 4,520–5,316 个可见光学像素。透明中心 WinUI VisualTreeHelper 命中与原生 WM_NCHITTEST（HTCLIENT）均通过。两组各 240 次原生移动同时 GPU 动态背景，P95 为 9.85/9.17 ms、最大 14.65/11.66 ms，均无 >16.7 ms 回调。

## 自动黑白文字（仅液态玻璃）

外部实时材质中心仍完整透明。固定卡片/独立详情窗根据可见的透明内边距，按 WCAG 线性相对亮度决定使用黑字还是白字；使用小样本中位数和两个不同的切换阈值，反转至多追加一次 650 ms 确认。静止刷新间隔 **120 秒**，初次进入、可见性恢复或动作稳定后防抖 **350 ms**。不可见时挂起订阅，全部不可见时共享 Timer 停止。本功能不改变插件明确指定的颜色、其他材质及保存的主题设置。

每次最多读取 8 个必要的空白点，先后校验采样点属于本进程的可见 HWND 且未被遮挡。单后台队列，批量最多6张卡片，一次只运行一批。RGB 立即规约为亮度，仅在内存使用，不截图、存图、上传，也不隐藏窗口或改变录屏/截图保护策略。全屏媒体、尺寸不足、无有效采样、高对比度等情况下使用原有文字主题；混合/高动态 HDR 等背景只能近似，快速变化的壁纸可能最多滞后约2分钟。

实机受控自有背景夹具验证：实际 TextBlock 白字 RGB(255,255,255) 到黑字 RGB(0,0,0)，首次一次取样、静止和隐藏/拖动不额外执行、恢复后只一次确认、关闭时拒绝过期结果。透明模式 alpha 仍为0。96/144/192 DPI 采样几何由单元测试验证；真实第三方壁纸及其对遮挡/取色的限制未在用户桌面测试。

## 窄边液态光和实际折射

自有背景的真实镜缘位移增强且保持中心不变；严格不变形任意外部 HWND 内容。外部实时材质新增长度有限的 GPU 渐变焦散光，随指针方向在圆角边缘流动，按压加强，静止或不可见时没有额外动画循环。仅当 GPU 支持时启用流动光；否则退回原无色调的静态边缘，不回退成白雾。

独立 WinUI 窗口实测，顶部到右侧的流动高光改变 5,962 个边缘像素；中间态有 3,729 个与起点/终点不同的像素，按压改变 5,568 个，中心 0；动态背景和文本对比度复验通过。

## Owned dashboard image: real Direct2D shader and stable scrolling

The configured dashboard image now has an independent GPU bitmap, shared per compositor and file revision. `OwnedLens.hlsl` adapts the continuously rounded-rectangle normal and Snell-law profile from [LiquidGlassWinUI](https://github.com/luckyelysia/LiquidGlassWinUI), under its MIT license retained alongside the shader. The compiled `OwnedLens.bin` is reproduced using `scripts/compile-owned-liquid-glass.ps1` (Windows SDK 10.0.26100.0). It is a documented Win2D Direct2D `PixelShaderEffect`; the app does not load or hook private WUCE interfaces, downgrade the SDK or capture the desktop.

The visible rim alone is refracted with a coherent RGB ray and negligible bounded spectral correction; the unpainted center shows the actual dashboard image. A scroll-relative map remains stable while the image and card move together. If relative geometry or file changes, the old ray is discarded and the clear center remains unchanged until a correctly aligned GPU surface is ready. No per-frame re-rendering, no white fallback flash during ordinary transparency, no surface for off-viewport/hidden cards. Higher contrast or disabled system effects intentionally retain the accessible solid fallback. The app-owned light map is used by the same two-minute scheduler; no native screen sampling for this branch. The narrow black/white hysteresis overlap is defined by actual 4.5:1 contrast for sampled luminance, with one bounded confirmation on reversal. Mixed colors may still require a different local design.

Real WinUI fixture: 12 rapid ScrollViewer changes, center maximum RGB error 0 and zero GPU submissions while continuously visible; offscreen surface released, one redraw on reveal, successful material reselect. The previous seven-tap shader showed 7,392 changed edge pixels, including 6,002 with artificial chromatic separation. This was intentionally replaced: the neutral GPU test shows 3,519 spatially displaced edge pixels, zero changed interior pixels and zero colour separation on grayscale. Real text uses white (RGB 255) on the mapped dark-blue region and black (RGB 0) on the mapped bright region. The synthetic background and independent hidden fixture are not the user's desktop. External windows still use live transparent composition with localized directional highlights, not arbitrary cross-window shader refraction.
The sparse owned-image visibility grid was also checked against two short-lived, non-activating fixture-only Win32 windows: completely covered means no image access, uncovering returns one valid mapped result. WindowFromPoint is used for geometry metadata only, not pixel capture. Offscreen card sampling was independently rejected. The #74/#76/#77 gray cases verified the 4.5:1 boundary and the bounded confirmation.

### Neutral clear-glass optics and pointer response

The old seven separated wavelength samples had a physical spread of up to 10px. High-contrast edges could become bright green/magenta slabs. The revised rounded SDF blends its inner and corner normals continuously. One full premultiplied RGB colour is sampled at the real Snell-law-displaced point; two optional subpixel wavelength taps are bounded to 0.30 physical pixels, 4% contribution, and one 8-bit code at most. Grey samples suppress hue correction entirely. All sample coordinates stay inside the aligned source texture. The static coat's alpha/profile is unchanged but its RGB is achromatic, reproduced by `generate-liquid-glass-masks.py`; the moving glint is also white rather than hardcoded colour.

The direct GPU fixture checks high-contrast neutral stripes, six uniform RGB/skin/dark/translucent swatches (exact BGRA and premultiplied alpha), an independent natural-colour gradient with neighbouring-source bounds, and all previous scrolling/contrast/visibility checks. On the controlled run: neutral edge 3,519 / centre 0 / max channel spread 0; uniform swatches max byte error 0; natural palette 4,398 refracted edge pixels / centre 0 / out-of-source colour range 0.

The ordinary liquid-glass material has a small, colourless, pointer-local radial diffuser using a fourth retained Composition brush input with no new capture source, image upload, per-frame app timer or pointer-triggered ray rendering. Entry and press expand gently; pressed opacity is slightly stronger; leave fades to zero after 210ms. Shape/opacity keyframes are finite, and the position alone is updated directly at most once per 10ms. Reduced-motion uses static, immediate properties. Hidden/unloaded/disconnected cards reset the gradient; unsupported optional fourth input falls back to the original clear optical graph, not an opaque tint. The lightweight external fixture verifies transparent pixels, moving geometry and pointer-light lifetime.
### Reference-style pointer field (next revision)

The small radial glow is retained; app-owned content can also use a local ray magnifier, implemented with a separate retained public Composition effect graph using the very same already-aligned texture. A position-driven magnification and a finite 145ms velocity translation are independent of the base meniscus; the edge-local specular mask is never a standing face tint. On an app-owned background, the interactive lens uses the existing real GPU image; on ordinary external mode 4, only the local directional lighting and soft pointer glow respond. The MIT reference and attribution are bundled in the glass asset directory. The external wallpaper capture mode and helper were removed; legacy stored material 5 maps to mode 4. No wallpaper capture source or private Composition shader hook is installed. Existing authorization disk files are ignored, not read or deleted.

### Retired external refraction and final ordinary-material regression

The prior live-capture material has been removed. Global and per-card stored
value 5 are read as ordinary liquid material 4 (without writing the user's
configuration); unknown overrides still inherit. The settings no longer offer
a source, a capture frequency or an authorization. The retired process flag
fails closed rather than entering normal app startup. There is no wallpaper
capture implementation or reactivation path in this source. Old configuration
files and exported user artifacts are untouched.

The isolated actual WinUI ordinary-material probe passed both themes:
8 solid-source cases each had 20,976 center pixels with max RGB error 0;
transparent native and XAML hits remained interactive; dark/light 240 moving
callbacks had P95 9.47/9.01ms, zero above 16.7ms. The local soft pointer light
changed 4,556 hover / 8,428 press pixels with zero leave difference and max
local red-channel delta 21, and no external scene texture was bound. Owned-image
lens, scrolling (12 rapid offsets, zero new texture uploads), hidden release,
black/white contrast, sleeping low-frequency scheduler and covered regions
passed. Only synthetic test windows were imaged.

The expanded stack uses a separate native compositor backdrop for the desktop
work area only (see `../ExpandedDesktopBlurProbe/README.md`), not a blur on
card content. The separate cross-process fixture passed input hit routing,
no-activation, work-area bounds, full/partial cover metadata, hide/cloak cleanup,
and reversible fade with a single HWND; creation 41.86ms before fan motion,
241 steady callbacks P95 8.77ms, zero above 16.67ms. It did not measure external
DWM background pixels or physical screen scanout.

### Synchronized split flight performance on the merged source

The isolated five-card native menu fixture compared the previous release to the
new staged split, including five different restored homes/sizes and plugin
lifecycle checks. All numbers are this test machine, not physical FPS.

| Metric | Previous (plain) | Merged plain | Merged ordinary liquid |
|---|---:|---:|---:|
| Moving callback P95 (ms) | 35.1 | 8.8 | 8.8 |
| Moving callback max (ms) | 48.7 | 16.6 | 11.2 |
| Newly created HWNDs overlapping flights | 4 | 0 | 0 |
| Root visible feedback (ms from native invoke) | 40.3, no preparation cue | 41.1 | 38.1 |
| First additional card visible (ms) | 129.2 | 291.0 | 315.3 |
| Last additional card visible (ms) | 350.4 | 291.0 | 315.3 |
| All four additional cards accept input (ms) | 350.4 | 624.3 | 657.2 |

The new flow intentionally prepares all HWNDs before visible flights, showing a
small immediate preparation cue on the original card. All four extra cards
appear together, travel concurrently, and enable input together on landing;
heavier plugin/sensor activation then runs separately (plain final 740.8ms,
ordinary liquid final 782.4ms from click). The overall dispatcher gap in the
ordinary liquid trial still reached 66ms during setup, not during flights.
This is a measured delay/smoothness tradeoff, not a promise of zero stalls.
