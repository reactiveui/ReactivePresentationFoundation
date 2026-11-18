# Headered content layout compatibility callers

The genuine and actual SDK projects link the same physical `Shared/Calls.cs`. They use only public WPF APIs. Build the genuine project with a WindowsDesktop targeting pack; build SourceSdk with `RpfRepositoryRoot` pointing to this repository, `RpfRuntimeDirectory` pointing to the selected six-family implementation18 directory, and `RPFCompilerPath` pointing to the real compiler DLL with its deps/runtimeconfig companions. The portable SDK selects net10.0 from the declared Windows target. All original source/project bytes are retained.

For the source-owned compatibility host:

```
dotnet build validation/HeaderedContentLayoutDispatch/Host -c Release
dotnet validation/HeaderedContentLayoutDispatch/Host/bin/Release/net10.0/Host.dll RUNTIME ACTOR unused HeaderedContentLayoutCalls HeaderedOverrides
```

Use absolute runtime/actor paths. The same type exposes `Control`, `ContentForward`, `HeaderedWithoutHeader`, `HeaderedForward`, `EmptyTemplateOverride`, `PortableGeometry` and `Observe`. Marker31 succeeds, marker0 is a contract failure, exceptions are separate errors. Native Windows behavior was not executed here; the genuine reference proves compilation/signatures and its unchanged binary tests the RPF runtime.

`Journal` and `Journal002` use RPF-only Factory/Bounds/VisualChildren observations; they are not native ordering or theme oracles. Types/methods are `HeaderedContentBeforeCalls.Run` and `HeaderedContentBeforeSupplementCalls.Run`. The original BEFORE-labelled actor source is intentionally unchanged when replayed AFTER; actual host owner hashes identify the runtime epoch. `Measure` type `HeaderedContentMeasureCalls.Run` has32 fixed scalar modes, bounded512 warm iterations/32warmup and16cold/2warmup, physical-thread and positive-allocation controls. CPU ticks are diagnostic only. Run the exact same compiled actor before/after; rebuilding changes the comparison.

`Dashboard` compiles the real window and shared scene sources through the actual SDK as a library; type `HeaderedContentDashboardCalls.Run` performs layout and routed mode/resize Clicks through all ten modes. It does not show a native window or build the complete dashboard executable/XAML. For visible software output use `dotnet run --project validation/LayoutControlLab -- OUTPUT`; its 23 PNGs and JSON include actual header/content bounds, pixels, hits and callback counts.

`BodyAudit` compares only our before/after PF implementation bodies plus genuine public reference declarations. No Microsoft implementation bodies are inspected. Its explicit projection compares all own type/member/attribute/default metadata, fields and executable symbolic IL/locals/EH, permitting exactly the two old Core body changes and two internal additions; assembly attributes/MVID/PDB/version transport are outside that projection. No generated-name map is used. `XmlProof` validates every TRX outcome/definition/counter and actual process exit. These proof tools are supplementary and do not replace normal project/analyzer compilation.

See [the compact evidence](../../docs/validation/headered-content-control-layout-dispatch/README.md) and [the user guide](../../docs/guides/headered-content-layout-dispatch.md). Frozen original binaries/raw reports remain ignored with pinned identities; they are not copied into source control.
