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

## Shared desktop detail contexts and rapid scene changes

The one native work-area layer is also used by a desktop insertion preview and
an ordinary expanded single-card detail when the relevant material is liquid
glass. A same-monitor, same-detail-HWND, still-adjacent layer can be carried into
another detail/fan or have its intentional close fade reversed. Source pointer
capture remains with the compact drag host; the visible incoming marker is in
the detail above the blur. Plain groups/details never obtain a backdrop. A
cancelled preview may hide the detail before the visible 180ms fade ends; only
that deliberate, bounded fade may keep the anchored layer temporarily. Unsolicited
hide, cloak, invalid geometry, teardown and external full cover remain fail-closed.

The controlled native fixture passed Exit 0: 242 steady callbacks P95 9.09ms,
zero over 16.67ms; 72 intentional hidden-close/rapid-reopen callbacks P95 9.06ms,
zero over 16.67ms, same HWND on reversal, different-work-area reuse rejected,
and destruction after close. Separate synthetic processes showed correct disabled
click-through hit routing, ordinary application z-order and unchanged focus.
The actual DWM external background pixels and physical scan-out were not measured.

The separate private full-app WinUI regression (offscreen, fixture-owned parent
and configuration only) initially reproduced a real edge case: cancellation and
immediate preview re-entry before XAML layout yielded zero measured geometry.
Using the target compact HWND bounds and DPI only when measured bounds are
missing, without forcing layout, resolved it. The same-tick regression on
`cfd8531f` passed 94 assertions, zero failures, with production source hashes
and private entry-point replacements verified against its PDB. It exercised
single-card large detail, actual insertion/track/cancel/instant re-entry with
the same backdrop handle, actual drop/remerge, two-member group preview, fan
paging to detail handoff on the same handle, plain-material exclusion, normal
close/dismiss, focus and one-layer/native-order checks. Previous board tear,
remerge, expanded split and five independent restored desktop homes passed.
An additional real desktop pointer tear/cancel gesture was not injected.

There were 563 actual mixed-scene composition callbacks (P95 10.37ms, 11 over
16.67ms, 4 over 33ms, max 108.74ms, including initial creation/layout), and at
most one live blur layer. The five-card split motion itself had 36 callbacks,
P95 15.2ms, max 16.9ms, zero over 25ms or 40ms and zero native-window creation
overlapping motion. All these are measured callbacks, not a physical 60FPS or
zero-stall promise. No user desktop, wallpaper, or normal app was captured.
