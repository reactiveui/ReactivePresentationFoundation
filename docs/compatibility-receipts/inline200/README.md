# Inline font, embedded UI and visual-container receipt

Validated on Linux x64 on 24 October 2026 using Debug `net10.0` outputs. This receipt covers the portable range formatter, embedded UI islands, baseline properties and retained container state. It does not establish full WPF compatibility.

The primary implementation reference is dotnet/wpf `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. A metadata comparison against `Microsoft.WindowsDesktop.App.Ref` 10.0.13 checked the declared public/protected shape of `ContainerVisual`, `VisualCollection`, its enumerator, `Effect`, the new baseline members, inline endpoints and `InlineUIContainer` constructors. Reference assemblies omit implementation-private setters and static constructor details; those are checked against implementation source instead.

## Local validation

Strict builds of PresentationCore, PresentationFramework, Skia and the affected test projects passed with zero warnings and errors. The first media run used stale restore assets missing the already-declared Clipper2 dependency; restoring the test graph and rebuilding resolved that runtime failure.

- Media foundation: 18 new cases passed, zero failed or skipped.
- Presentation regression cohort: 1,971 cases passed together, plus 19 implicit-style cases in an isolated process; zero failed or skipped. This includes the initial 23 new inline cases.
- Document/editor cohort: 179 additional cases passed, including four new embedded-object ownership, clipboard and undo regressions; zero failed or skipped.
- Skia rendering cohort: 117 cases passed, including three new pixel tests covering effective run fonts/brushes, embedded child rendering and retained container transform/clip/opacity/mask state; zero failed or skipped.
- Native probe: the same C# production-object checks passed under JIT and a Linux x64 Native AOT ELF executable.

The native source is [InlineProbe.cs](InlineProbe.cs). It does not exercise editor undo serialization or arbitrary custom controls. Create a temporary `net10.0` executable project with implicit usings and nullable enabled, disable default compile items, include that file, reference the built PresentationFramework output DLLs, and add `ReactiveUI.Primitives` 9.0.0 and `Clipper2` 2.0.0 package references. Build and run the managed executable, then publish and run:

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-inline200-native/Probe.csproj \
  -c Release -r linux-x64 -p:PublishAot=true \
  -o /tmp/rpf-inline200-native/native -m:1 -nr:false
/tmp/rpf-inline200-native/native/Probe
```

Both modes print `inline-font-ui-baseline-container: PASS`. The checks cover effective font sizing, embedded-element ownership, layout baseline and island offset, container transform/clip bounds, transformed hit testing and removal of old visual ancestry. The deterministic backend avoids native font/window dependencies. Native publication retains IL2104 trim warnings for WindowsBase, PresentationCore and PresentationFramework; this is not a warning-free or general Native AOT compatibility claim. Actual Skia painting is checked separately by managed pixel tests.

The retained probe source SHA-256 is `26518a07cbf646a3bc44f46dbecab5b14bb47a7565aafbac9f430cb6ee36bb50`; the tested native executable SHA-256 is `06a79f14b08f04615a94d41ea696ce92c3674bf93908aba84f85bff8230fae4d`. Executables are not committed. Adjacent text logs retain the scoped managed and native results.

## Remaining parity work

Range backgrounds, text decorations, text effects and `Inline.BaselineAlignment` need rendering support. Full TextFormatter contextual shaping, bidirectional text and Unicode line-breaking parity remain unproven. Non-generic `IList.Add(UIElement)` wrapping, additional TextBlock interfaces and visual overrides, and DrawingVisual's canonical ContainerVisual base hierarchy remain separate gaps. Intermediate physical-island cleanup timing during child replacement needs a WPF runtime oracle. These limits keep the inline-formatting queue item partial.

The embedded-object history correction preserves live identity during unrelated text edits and independently reconstructs deleted content. It does not replace the whole WPF text-tree undo engine. Generic payload capture currently occurs when a completed document change publishes, after logical removal; custom serialization depending on inherited context may differ from WPF's pre-deletion capture. Exact `Image` objects use typed snapshots of writable local configuration and cloned Freezable resources, including in-memory bitmap data. Custom types that cannot be serialized remain usable while live; deleting or copying them can fail explicitly. WPF's parse-failure fallback during deletion undo is not implemented here. Their general XAML/AOT serialization behavior is not established by this receipt.
