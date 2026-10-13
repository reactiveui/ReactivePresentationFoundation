# Nexus Operations dashboard

A shared-source infrastructure dashboard composed from twelve custom UserControls in a separate control library, a standalone ReactiveUI.Primitives telemetry service, and a WPF application. The main window opens three live views: fleet diagnostics, alert command center, and resource observatory. Every window binds to one view model and one 20 Hz producer.

## Run

From the repository root, after building the local RPF verification packages:

```powershell
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0 -p:RPFBackend=Portable
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -f net10.0-windows -p:RPFBackend=WindowsWpf
```

Both UI projects include `.csproj.before` files whose only difference is `Microsoft.NET.Sdk` instead of `RPF.Sdk`. Build those baseline projects with `RPFBackend=WindowsWpf` to select the Windows framework matrix. No backend-specific application or control implementation is used. The optional benchmark probe is injected through `RPFAdvancedProbeSource`; it is separate instrumentation for software rendering.

## Workloads and controls

The live interface has search, alert filtering, two-way operator-name editing, pause/resume, a thermal policy slider, alert acknowledgement, progress visualization, styles, a button ControlTemplate, an ItemsControl DataTemplate, and a bounded event history. The twelve controls are BrandHeader, StreamStatus, ThroughputCard, LoadCard, TemperatureCard, AlarmCard, FleetToolbar, SensorTile, FleetList, AssetDetails, EventHistory, and OperatorPanel.

`TelemetryGenerator.CreateFrame(sequence, sensorCount)` produces deterministic values and synthetic timestamps separated by 50 milliseconds; `CreateBatch` prepares replay workloads. Sensor counts and seeds are explicit. `DashboardViewModel.ApplyFrame` updates existing observable models. `MainWindow` coalesces pending live frames to keep the UI dispatcher bounded and exposes `CoalescedFrames`. Closing the owner disposes the feed and closes all auxiliary windows.

Interactive use materializes up to six fleet rows. `DashboardViewModel(sensorCount, materializedRowLimit)` exposes `MatchingSensorCount`, `MaterializedRowCount`, and `MaterializedRowLimit`. Benchmark initialization sets the row limit equal to the sensor count, so 16/64/256 cases increase both model and materialized UI complexity. Search and alert filtering can reduce row count independently.

`DashboardBenchmarkWorker.Initialize` creates the four windows and prepares 128 frames without starting the live service. It caches each window's `FrameworkElement` content root at a fixed size of 1280 by 800 DIPs. `Binding` applies one prepared frame, while `Layout` explicitly invalidates measure, measures, arranges, and updates layout for each cached root at that size; it does not resize the native windows. `Render` completes software rasterization using the injected probe. Construction, content-root setup, frame generation, and the initial binding and layout are outside timed operations, as are live producers and IPC. `Cleanup` closes all windows and releases the software surface.

## Current limits

RPF Grid composition currently overlays children; the dashboard deliberately uses nested StackPanels instead of relying on Grid rows or columns. Fleet rows are materialized ItemsControl children: virtualization, scrolling, DataGrid, charts, and docking are not claimed. The history uses a bounded text list rather than a chart. Large row stress cases can exceed the viewport and are workloads for measurement, not a production navigation design. Native screenshots and portable screenshots must be inspected separately: software rendering comparison does not measure desktop presentation latency.

## Incremental WPF control catalog

`ControlCatalogWindow` hosts a separate `ControlCatalog` UserControl with stable named controls for probes. Open it with the main window's Control catalog button. Operator edits, alarm filtering, pause/resume, slider policy, progress, observable history, header templates, GroupBox, Expander and RadioButton exercise the shared live model. The catalog also shows `VisibleSensors` in single and multiple-selection ListBoxes, with an item template bound to each sensor name; changing the search while paused exercises collection removal and insertion without advancing telemetry. Its explicit Stream and Operator tabs bind their content to shared model properties, and a Separator provides a simple presentation element. The acknowledgement button forwards an event to the window and calls the existing view-model action.

The catalog is separate from the existing four-window benchmark scene. It covers current portable concrete controls plus supported presentation elements; abstract WPF base classes are exercised through their concrete subclasses. The [compatibility ledger](../../docs/control-compatibility.md) lists the full public Microsoft WPF Control-derived inventory, missing implementations, scenario IDs, and pending OS validation. Building either backend does not establish full control parity or cross-platform native interaction success.
## Rich report editor

Use **Rich report editor** in the main dashboard to open the large editable operations report. The reusable `RichTextRibbon` UserControl raises `EditRequested` events; its host applies formatting to the selection or future caret input. It provides font family/size, bold/italic/underline, foreground/highlight colors, paragraph alignment, clipboard operations, undo/redo, and image/hyperlink insertion.

The seeded document includes styled text, four paragraph alignments, an embedded local bitmap, a sample hyperlink, Unicode text, and enough content to demonstrate scrolling. Stream controls save an in-memory snapshot and load it back. **Inspect all formats** exercises Text, UnicodeText, RTF, HTML, XAML, and XamlPackage where the active backend supports them. Native WPF does not support HTML or UnicodeText through `TextRange.Save`; the same shared source reports those capabilities via `CanSave`. Unicode text remains a supported clipboard format. Plain text intentionally omits rich formatting. The editor opens only on the explicit dashboard button, so benchmark scenes retain their existing window set.

The injected dashboard smoke probe opens this window, checks its editor bounds and embedded content, invokes the ribbon, verifies selection and caret formatting, round-trips the four native WPF stream formats, and performs copy/paste. Separate TUnit tests exercise keyboard input with combined future-input formatting and independent clipboard writer/reader processes. Native interaction, font fallback, bidi text, scrolling chrome and document structures still have compatibility gaps; the demonstration is not proof of complete RichTextBox parity.

