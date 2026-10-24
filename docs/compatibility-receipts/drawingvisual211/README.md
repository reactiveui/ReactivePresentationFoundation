# DrawingVisual container and hit-test receipt

Validated on Linux x64, Debug `net10.0`, 24 October 2026. `DrawingVisual` derives from `ContainerVisual`, inherits its children/state/bounds contracts, and overrides the canonical protected point and geometry hit-test methods. `Visual` exposes the corresponding protected virtual methods. Retained local content bounds remain cached independently from child bounds, avoiding getter recursion.

The reference is dotnet/wpf `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The focused [metadata receipt](api-declarations.json) compares actual built declarations with Microsoft.WindowsDesktop.App.Ref 10.0.13. All six WPF-declared DrawingVisual members and its base/type/interface/assembly shape match. The existing RPF `RenderDrawing` extension is additional. The receipt also captures the new Visual slots; it does not audit every WPF API or custom attribute.

Geometry traversal maps the original query into child coordinates and follows painter order. Visual clips reject disjoint queries while retaining the original query for containment classification, following pinned Visual.cs. Retained drawing clips instead intersect the actual visible ink. Primitive/path fill and widened stroke use geometry operations rather than bounding rectangles alone. Rectangle regions retain their live Pen, including join settings.

## Validation

- Strict Core, PresentationFramework and Skia source builds: zero warnings/errors.
- Strict Media test build: zero warnings/errors; 43 selected cases passed, including nine new DrawingVisual cases, zero failed/skipped.
- Strict Presentation and Skia test builds: zero warnings/errors. The focused DrawingVisualInk fixture passes all 16 existing cases; 119 selected Skia cases pass, including two new parent/child compositing tests, zero failed/skipped.
- The same [C# probe](DrawingVisualProbe.cs) passed under JIT and Linux x64 Native AOT, printing `drawingvisual-container-geometry: PASS`.

The probe checks own-versus-descendant bounds, null child slots, transformed point hits, ellipse corner misses, child-local geometry queries and clipping. Reproduce in a temporary `net10.0` executable project with implicit usings and nullable enabled, the probe as its sole compile item, references to the built PresentationFramework output DLLs, and package references to `ReactiveUI.Primitives` 9.0.0 and `Clipper2` 2.0.0. Build/run managed output, then:

```sh
DOTNET_PROCESSOR_COUNT=2 dotnet publish /tmp/rpf-drawing211-native/Probe.csproj \
  -c Release -r linux-x64 -p:PublishAot=true \
  -o /tmp/rpf-drawing211-native/native -m:1 -nr:false
/tmp/rpf-drawing211-native/native/Probe
```

Source SHA-256: `640be965df5f47ca3da6e46553882966695cc52e8fd1f56ca35d38880101ecd6`. Tested native executable SHA-256: `b5c3dca41c415c63d7ad3a4b4858cbeebd448dded57385224d6eb082620251f5`. Native publication retains one WindowsBase IL2104 assembly trim warning. Executables are not committed; this probe does not test native font, Skia or window integration.

## Remaining limits

Existing glyph and drawing-resource ink regions can use conservative bounds. The geometry stroker does not yet implement complete DashStyle and line-cap precision. Full UIElement protected HitTestCore override parity remains separate; point traversal retains the existing UIElement and Viewport3D branches. The new geometry path covers the scoped two-dimensional retained tree, not universal WPF geometry/rendering equivalence. Inline formatting, text effects, TextFormatter and other documented API gaps remain open.
