# Process and TCP tables: WinUI performance check (2026-12-24)

**Scope:** the process list in Hardware Details and the TCP connections table in Traffic Monitor. This does not measure application startup, drivers, export, the separate connection window, or the entire application's frame rate.

## Method

* Compare Release x64 against the five corresponding source files from `745d1d3`, using the same isolated WinUI host, synthetic inputs, window size (1150 × 860 physical pixels) and .NET target. The host opens real page instances in a non-activating Window. No sampler, driver, user preferences, or production single instance is involved.
* Process table: populate 512 records, then take 12 snapshots changing counters on eight records, and switch eight times between the native search box's substring and empty input. The page had 512 models, or 513 native ListView items with its group header. Synthetic processes have no main windows; real hung-window detection latency is **not** covered.
* TCP table: populate 128 unique reserved-address connections and refresh 12 times; alternate bottom/top via the native ScrollViewer six times. The two builds reported the same 128 logical entries, same first/last keys and 3840-DIP extent, 169-DIP viewport. Sampling keeps the same sort order; high-churn reorder and popout have not been separately profiled.
* Time the synchronous UI action with Stopwatch and record allocated bytes **on the UI thread only**; these measurements include synthetic snapshot generation but exclude subsequent layout, paint or background work. Separately record XAML CompositionTarget.Rendering intervals while the stage is active. Render notifications are demand-driven and are not DWM-present or GPU frame measurements. Opening times below are the single first sample in each fresh test process, not full user-perceived page-open latency.
* Run A/B/B/A plus an additional A without replacing or closing the production application; all probes exited successfully and kept foreground focus unchanged. Discard the first A from the timing ranges below because it overlapped the tail of another build. Two valid runs per configuration are a narrow check, not a statistical guarantee.

| Scenario | Baseline | Candidate |
|---|---:|---:|
| TCP: apply first 128 entries on UI thread | 218–406 ms | 10.8–12.1 ms |
| TCP: most expensive of 12 sample applications | 21.6–45.0 ms | 0.8–0.9 ms |
| TCP: all 12 samples, UI-thread allocation | 2.38–2.40 MiB | 0.95 MiB |
| TCP: native row elements, open / sampling / after jumps | 128 / 128 / 128 | 7 / 9 / 10 |
| Process list: all 12 samples, UI-thread allocation | 6.82 MiB | 2.70 MiB |
| Process list: most expensive of 8 search operations | 16.6–17.0 ms | 9.5–9.8 ms |
| Process list: all 8 search operations, UI-thread allocation | 4.01 MiB | 1.46 MiB |

The process table's first sample still costs roughly 60 ms. Worst candidate render notification intervals were about 33 ms during process search and 16.9 ms on full-height TCP jumps (baseline jumps: 10.0–10.7 ms). Virtualization trades some work on an extreme jump for far less work on first load and live updates. Do not report a universal 60 fps pass. Physical touchpad input, GPU/DWM presents, high-frequency reordering and real process actions were not tested. The isolated test binaries are **not** user-installable releases.
