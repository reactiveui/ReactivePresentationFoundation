# Desktop interaction controls

Use these controls for repeated actions, draggable handles, resizable grid panes, masked input and transient desktop help. They use the familiar `System.Windows`, `System.Windows.Controls` and `System.Windows.Controls.Primitives` namespaces. All managed controls covered here remain classified **Partial**. The portable implementation remains a subset of Microsoft WPF; the examples below describe its implemented behavior and current limits.

## Buttons and repeated actions

`ButtonBase.ClickMode` chooses when an action runs. `Release` is the default for `Button`; `Press` is the default for `RepeatButton`. `Hover` activates on pointer entry. A `RepeatButton` starts with an action and continues while its pressed gesture remains active. `Delay` and `Interval` are milliseconds: the portable defaults are 250 and 33. Delay accepts zero; interval must be positive.

```xml
<StackPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
  <Button Content="Apply on release" ClickMode="Release" />
  <Button Content="Apply on press" ClickMode="Press" />
  <RepeatButton Content="Hold to increase" Delay="300" Interval="75" />
</StackPanel>
```

Assign a normal `ICommand` to `Command`, or handle the routed `Click` event. `IsPressed` is read-only. Pointer exit pauses the pressed state; re-entry resumes it. Releasing, disabling, losing capture or unloading cancels the active gesture. Space supports keyboard activation and repeating; Enter performs one action. Hover mode uses pointer interaction. Default portable faces distinguish normal, pressed and disabled states; a custom template owns its appearance.

## Drag handles and resizable panes

`Thumb` raises routed `DragStarted`, `DragDelta` and `DragCompleted` events. Drag deltas describe movement; `DragCompleted.Canceled` identifies cancellation. Use `CancelDrag()` to cancel a gesture. A thumb reports motion but does not reposition itself automatically.

```csharp
var handle = new System.Windows.Controls.Primitives.Thumb();
handle.DragDelta += (_, args) =>
{
    System.Windows.Controls.Canvas.SetLeft(
        handle,
        System.Windows.Controls.Canvas.GetLeft(handle) + args.HorizontalChange);
};
```

Set the initial `Canvas.Left` to a finite value before using that example. Use `GridSplitter` when movement should resize neighboring grid definitions instead:

```xml
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
  <Grid.ColumnDefinitions>
    <ColumnDefinition Width="*" MinWidth="120" />
    <ColumnDefinition Width="8" />
    <ColumnDefinition Width="*" MinWidth="120" />
  </Grid.ColumnDefinitions>
  <Border Grid.Column="0" Background="White" />
  <GridSplitter Grid.Column="1" Background="Gray"
                HorizontalAlignment="Stretch"
                ResizeDirection="Columns"
                ResizeBehavior="PreviousAndNext"
                DragIncrement="1" KeyboardIncrement="10" />
  <Border Grid.Column="2" Background="LightGray" />
</Grid>
```

For stacked panes, use row definitions and `ResizeDirection="Rows"`. Choose `ResizeBehavior` explicitly when the intended pair matters. Adjacent minimum and maximum sizes constrain movement. Star tracks retain proportional sizing after resizing. Arrow keys resize a focused splitter; Escape cancels an active drag. `ShowsPreview="True"` defers track changes until release, and `PreviewStyle` can customize the preview.

The preview is drawn through the splitter's own rendering path, rather than a full WPF adorner layer. Parent clipping and sibling drawing order can affect it. Right-to-left layout and `FlowDirection` resizing parity are not implemented.

## Masked input

`PasswordBox` is sealed, matching the WPF inheritance contract. Earlier portable
builds exposed an additional protected virtual `OnPasswordChanged` hook; migrate
those subclasses to composition and the public `PasswordChanged` event, then
rebuild. Event routing and masked editing retain their existing behavior.

`PasswordBox` supports masked text entry, pointer and keyboard selection, deletion, `SelectAll()`, `Paste()` and `Clear()`. `PasswordChar` defaults to the filled circle U+25CF. The mask contains one character per UTF-16 code unit. `MaxLength="0"` means no configured length limit; retained passwords still have a hard limit of 65,536 UTF-16 code units. A positive `MaxLength` constrains user entry and paste within that hard limit. Assigning `Password` directly bypasses `MaxLength`, but an assignment exceeding the retained-buffer limit throws `ArgumentOutOfRangeException`.

```xml
<PasswordBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             MaxLength="64" PasswordChar="●"
             FontFamily="DejaVu Sans" FontSize="20" />
```

`Password` is an ordinary CLR property, not a dependency property for binding. Reading it creates a plaintext string owned by the caller. `SecurePassword` returns an independent, read-only `SecureString` snapshot; dispose that snapshot after use. The retained mask, text measurement and drawing paths use masked characters and the control's font settings. Mutable retained storage does not guarantee encrypted managed memory.

```csharp
using var snapshot = passwordBox.SecurePassword;
// Pass the snapshot to the application's authentication boundary.
passwordBox.Clear();
```

Clipboard export, undo history, drag-and-drop and native IME composition are unsupported. Paste depends on an available clipboard backend. Avoid logging passwords or retaining plaintext getter results in application state.

## Popup and tooltip surfaces

`Popup.Child` is presented in an independent desktop surface. Set `PlacementTarget` to an element in a shown window, choose `Placement`, then set `IsOpen`. The transient surface belongs to the target's containing window and closes with that owner. A child must be free of another visual parent.

```csharp
var popup = new System.Windows.Controls.Primitives.Popup
{
    PlacementTarget = actionButton,
    Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
    StaysOpen = false,
    Child = new System.Windows.Controls.Border
    {
        Background = System.Windows.Media.Brushes.White,
        Padding = new System.Windows.Thickness(12),
        Child = new System.Windows.Controls.TextBlock { Text = "Action details" },
    },
};
popup.IsOpen = true;
```

`HorizontalOffset`, `VerticalOffset` and `PlacementRectangle` adjust placement in logical units. Edge placement can flip to stay in the host's work area. `StaysOpen="False"` permits dismissal by outside input, deactivation and Escape. `Opened` and `Closed` report surface transitions. Replacing `Child` while open replaces its content; the previous child is detached.

`ToolTip` presents content through the same transient foundation. For explicit opening, set its target and placement before setting `IsOpen`. Its default `Mouse` placement requires a pointer position reported by the host; use `Bottom` or another target-relative placement for opening from a command.

Use `ToolTipService` for automatic hover help:

```xml
<Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        Content="Save" ToolTip="Save your current changes"
        ToolTipService.InitialShowDelay="400"
        ToolTipService.ShowDuration="5000"
        ToolTipService.BetweenShowDelay="100"
        ToolTipService.Placement="Bottom" />
```

The same settings have `Get`/`Set` methods in C#. `ToolTipService.IsEnabled` controls automatic help; `ShowOnDisabled` allows explanatory content on disabled targets. `ToolTipService.GetIsOpen(element)` reports service-owned open state. The service schedules on the owning UI dispatcher and follows native host pointer input; assigning help does not itself simulate pointer motion.

Portable native popup source includes Linux X11 and Wayland, Windows Win32 and macOS Cocoa paths. Their validation scopes differ:

| Portable host | Current evidence |
| --- | --- |
| Linux X11 | Five native popup protocol tests passed under Xvfb; the SDK-only lab ran through the real Rust/X11 host and produced six programmatic scene captures. Physical input and WPF parity remain unverified. |
| Windows Win32 | Windows GNU cross-target Rust checking and strict Clippy passed. Native execution and supported MSVC builds remain pending. |
| macOS Cocoa | Rust type/lint checking passed for both Apple architectures with foreign Objective-C compilation bypassed in an isolated dependency copy. Apple SDK compilation, Objective-C ABI/linking and runtime execution remain pending. |
| Linux Wayland | Core `xdg_popup` surfaces use owner-relative logical coordinates, nested transient ownership and compositor repositioning. The focused WSLg integration test presents, repositions and closes a popup subtree; broader compositor and physical-input coverage remains pending. |

The earlier full macOS cross-check was blocked without an Apple SDK; the later Rust-only checks do not replace a native macOS build. See [native popup validation](native-popups.md) for the detailed platform record. Unsupported hosts fail when opening a transient surface. The Microsoft WPF backend uses Microsoft's Windows implementation. Popup animation, full transparency behavior and accessibility/automation parity are outside this subset.

## Run the shared desktop lab

[DesktopControlLab](../samples/DesktopControlLab) uses one set of XAML and C# sources for both backends. Its `.csproj.before` differs from the application project only in the SDK name. The [Operations dashboard](../samples/OperationsDashboard/README.md) links those same `MainWindow*.cs` and `MainWindow.xaml` sources and opens the scene from its **Interaction lab** button. The lab belongs to the dashboard window and stops its runs when closed. Configure SDK resolution and the package feed as described in the repository [setup guide](../README.md), then run from the repository root:

```sh
dotnet run --project samples/DesktopControlLab/DesktopControlLab.csproj -c Release -p:RPFBackend=Portable
```

On Windows, select `-p:RPFBackend=WindowsWpf` to run the Microsoft WPF backend. Use a Linux X11 or Wayland display for portable execution. The retained programmatic capture commands below were recorded on X11; the native Wayland, Win32 and Cocoa paths have the validation limits listed above.

Hold the repeat button, compare press and release actions, clear masked input, drag the divider and open help or a message. The responsiveness and memory commands each stop after 120 scheduled updates. The memory run retains at most 24 activity rows. The background command queues at most 64 UI updates. Stop cancels the current run's pending results, and closing the window stops scheduled work.

The status shows elapsed session time and process managed memory. Those values are interactive observations, not isolated throughput or retained-memory measurements.

The injected [capture runner](../scripts/DesktopControlLabProbe.cs) writes baseline, masked, alternate-mask, resized, help and message PNGs plus configured font and track geometry. Supply an absolute output prefix and the runner source; normal lab builds omit it:

```sh
mkdir -p artifacts
RPF_SMOKE_REPORT="$PWD/artifacts/desktop-lab-report.txt" \
  dotnet run --project samples/DesktopControlLab/DesktopControlLab.csproj -c Release \
  -p:RPFBackend=Portable -p:RPFAdvancedProbeSource="$PWD/scripts/DesktopControlLabProbe.cs"
```

The capture runner uses Skia rasterization for the portable backend and `RenderTargetBitmap` for Microsoft WPF. It changes properties programmatically; it does not type passwords, drag with a physical mouse or inject operating-system input. Captures contain arranged control content, not operating-system screenshots. Review the images and report together. Configured font names are not a record of every fallback font resolved on the machine.

The **2026-10-14** SDK-only .NET 10 run used local `0.1.0-preview.0.89` packages and the real Rust/X11 host under Xvfb. Its six captures are [baseline](validation/desktop-interaction-2026-10-14/baseline.png), [masked](validation/desktop-interaction-2026-10-14/masked.png), [alternate mask](validation/desktop-interaction-2026-10-14/alternate-mask.png), [resized](validation/desktop-interaction-2026-10-14/resized.png), [help](validation/desktop-interaction-2026-10-14/help.png) and [message](validation/desktop-interaction-2026-10-14/message.png), accompanied by the [scene report](validation/desktop-interaction-2026-10-14/scenes.txt). The published captures and report preserve the local output bytes; they are not Microsoft WPF reference images. The report records password length and mask/font settings without plaintext. The published [validation manifest](validation/desktop-interaction-2026-10-14/validation.json) records evidence hashes and scopes.

## Tests and bounded benchmarks

The presentation tests cover control contracts; managed platform-input tests route synthetic input packets; raster tests inspect retained Skia pixels. These are separate scopes. From the repository root, run the projects with the configured Microsoft Testing Platform runner:

```sh
dotnet test --project "$PWD/tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj" -c Release -f net10.0
dotnet test --project "$PWD/tests/RPF.Platform.Rust.Tests/RPF.Platform.Rust.Tests.csproj" -c Release -f net10.0
dotnet test --project "$PWD/tests/RPF.Wpf.Skia.Tests/RPF.Wpf.Skia.Tests.csproj" -c Release -f net10.0
dotnet test --project "$PWD/tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj" -c Release -f net10.0
```

`DesktopControlRenderingTests` checks password-mask pixels, normal/pressed/disabled button faces, row and column splitter boundaries and clamps, tooltip ownership and independent content, default plain-string tooltip text contrast, and live popup-child replacement. Synthetic input tests do not establish physical operating-system input delivery. Headless host fixtures do not establish native window appearance or positioning.

The [interaction microbenchmarks](../benchmarks/RPF.Interaction.Benchmarks/README.md) measure actual managed dispatcher callbacks, repeated button gestures, splitter drags and masked input operations:

```sh
dotnet build benchmarks/RPF.Interaction.Benchmarks/RPF.Interaction.Benchmarks.csproj -c Release --disable-build-servers
dotnet run --project benchmarks/RPF.Interaction.Benchmarks/RPF.Interaction.Benchmarks.csproj -c Release --no-build -- --preflight
dotnet run --project benchmarks/RPF.Interaction.Benchmarks/RPF.Interaction.Benchmarks.csproj -c Release --no-build
```

Preflight verifies workload invariants before measurement. The runner uses virtual time, production Skia text measurement and bounded batches. Its output excludes native input, native window hosting, raster rendering, other-thread allocations and native allocations. Compare repeated runs using the same runtime, source closure and fonts. Measured performance results require their own source closure and method; the test counts below are not performance measurements.

## Recorded checks — 2026-10-14

| Linux check | Result | Scope |
| --- | --- | --- |
| Presentation | 744/744 passed on each of .NET 8–11 | Managed control contracts. |
| Rust platform | 116 passed, 2 Windows-only skips out of 118 on each of .NET 8–11 | Managed host/input fixtures; no physical input claim. |
| Skia | 127/127 passed on each of .NET 8–11 | Retained raster fixtures; no Microsoft WPF pixel oracle. |
| SDK | 184/184 passed on .NET 10 | Full SDK suite. |
| SDK-only dashboard | Strict Release build: 0 warnings/errors for .NET 8–11 | Local preview.0.89 packages; shared lab source compiles, runtime interaction not inferred. |
| Focused SDK compiler reruns | 18 desktop-interaction and 19 linked-page checks passed on each of .NET 10 and 11 | Subsets; do not add these reruns to the full-suite total. |

The current local package inspection found 15 coherent packages at `0.1.0-preview.0.89`, with two Linux x64 native payloads only. Windows/macOS runtime gates and complete six-RID distribution remain pending. The [validation record](desktop-validation.md) lists exact logs and preserves the earlier 616-test/preview.0.63 checkpoint.

## Compatibility boundaries

Portable timing defaults are fixed values; the WPF `SystemParameters` APIs are not implemented. Template parts, native themes and automation peers remain partial or absent; custom templates need validation with the selected backend. The splitter preview and right-to-left limits, password editing limits, Wayland exclusion, and native platform validation limits above apply even when the public names compile successfully. Compilation, behavioral tests, raster captures and native desktop interaction each provide different evidence; none by itself establishes complete WPF compatibility.
