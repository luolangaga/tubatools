# Expanded desktop backdrop proof

This fixture links only the production native desktop blur window, system
composition effect and native host geometry helpers. It does not load the
application, the old live-wallpaper provider, or read any desktop/user pixels.

Build:
`dotnet build scripts/ExpandedDesktopBlurProbe/ExpandedDesktopBlurProbe.csproj -c Release`

Run the resulting Tuba.ExpandedDesktopBlurProbe.exe with one new, absolute log
directory. On a compositor-capable Windows 11 machine it constructs two small
self-owned WinUI test windows, plus a simulated ordinary application window.
The lower test window contains synthetic high-contrast stripes and text. The
native blur layer is constrained to a rectangle covered wholly by that
synthetic lower window. It checks actual HWND z-order, work rectangle, unchanged
foreground focus, disabled/transparent input, hit target under the blur and
above it, rapid reversible fades, destruction when closed/hidden, and UI
composition callback intervals. A PrintWindow screenshot contains only the
foreground test card and can prove the foreground remains sharp; it cannot
prove the external DWM backdrop pixels or physical display scan-out.

Production uses DisplayArea.WorkArea (not OuterBounds), a single native popup
between the active desktop fan and its shell. The system composited effect
fades in only after the new HWND is positioned and visible. The foreground
detail host remains transparent. Work-area/monitor/DPI/z-order failure
removes the layer rather than raising it over other applications or applying a
fixed white tint. Tear-out removes the backdrop and pauses it during the
drag; if cancelled, the real fan reopens a fresh layer after settling.

## Verified on the 192-DPI development machine

Final independent Release build: no compiler warnings or errors. The real
native DWM host-backdrop + public DesktopWindowTarget creation, bind, and
show took 41.86ms; the production fan starts its storyboard only afterwards
while the host's native region is still empty. Settled 2-second sample:
241 foreground composition callbacks, P95 8.77ms, zero intervals above
16.67ms. These are application composition callbacks, not physical scan-out
or full-monitor GPU timing.

The actual lower source and competing upper window were separate fixture
processes. Without the layered transparent style the initial candidate did
not pass WindowFromPoint; the final candidate's layered+transparent window
did. The hit in the backdrop region routed to the independent lower
source HWND, the actual card remained hittable, and the area outside the
backdrop retained its original target. Foreground focus was unchanged,
WS_DISABLED and WM_NCHITTEST=HTTRANSPARENT also checked. No global mouse
injection was used; the test proves native hit routing, not a physical mouse
event. The independent ordinary application remained above the layer.
Complete vs partial cover metadata, offscreen foreground rejection, three
fade/open/close cycles, 45ms mid-fade reversal on one HWND, real hide and
DWM cloak were all validated. The own foreground PrintWindow image retained
735 sharp pure-yellow text pixels. External DWM backdrop pixels were not
captured and are not claimed as visually validated.

The layer is enabled only for a desktop fan containing at least one liquid
glass card; ordinary materials alone retain their old behavior. Native
foreground, cloak, visibility, work-area and DPI events replace polling.
After a full foreground cover or a cloak the layer is destroyed; a new
visible fan layout or re-expansion can create it again. Closing, tear-out
and application exit release all effect resources.

