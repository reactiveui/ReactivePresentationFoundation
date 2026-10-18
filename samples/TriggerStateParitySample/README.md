# Trigger state parity sample

This sample keeps one ordinary WPF XAML and C# source tree for Microsoft WPF and Portable RPF. It exercises advanced state resolution rather than platform-specific helpers:

- a `Style` derived with `BasedOn`;
- property `MultiTrigger`, `DataTrigger`, and ordered `MultiDataTrigger` conditions;
- nested `INotifyPropertyChanged` observation and explicit TwoWay bindings;
- complete `DataContext` replacement and retirement of the old source graph;
- local dependency-property value precedence and restoration after `ClearValue`;
- a `ControlTemplate` property trigger that addresses a named template child;
- template namescope lookup through `ControlTemplate.FindName`.

Build or run `TriggerStateParitySample.csproj` with `-p:RPFBackend=WindowsWpf` for Microsoft WPF on Windows, or `-p:RPFBackend=Portable` for packaged RPF on Windows and Linux. The source-backed wrapper in `validation/TriggerStateParitySample/SourceSdk` compiles the exact same files against the current runtime projects.

Set `RPF_TRIGGER_PARITY_SCENARIO=full` before launch, or pass `--full`, to execute every transition after the Window loads. A successful final receipt reports `PASS`, `stage=6`, `state=replaced-acknowledged`, `style=True`, `bindings=True`, and `template=True`; the separate template receipt reports the disabled named target at `0.35` opacity.

The scenario is platform-neutral. Event-triggered Storyboards, key-frame animation markup, COM/OLE, HWND hosting, registry access, and Windows shell integration are outside this sample. EventTrigger/Storyboard markup is not presented as portable parity until the corresponding RPF compiler/runtime surface exists; the operating-system integrations remain Windows-only.

The four-host validation matrix, analyzer receipts, and initial/final screenshots are recorded in [`docs/validation/trigger-state-parity-2026-10-18`](../../docs/validation/trigger-state-parity-2026-10-18/README.md).
