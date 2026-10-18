# Retained DrawingVisual parity sample

This sample keeps one ordinary WPF XAML and C# source tree for Microsoft WPF and Portable RPF. It uses four stable `DrawingVisual` children to prove:

- custom visual ownership, ancestry, identity, and painter order;
- retained rectangles, rounded rectangles, strokes, and current-overload `FormattedText`;
- WPF-shaped `EllipseGeometry` and `DrawingContext.DrawGeometry`, including live center/radius mutation, clone/freeze behavior, stroke-aware bounds, curved point hits, and ellipse clipping;
- live rounded `RectangleGeometry` drawing-state clips with balanced `PushClip` and `Pop`;
- live `SolidColorBrush.Color` and `Opacity` mutation without reopening the drawing;
- one mutable `LinearGradientBrush` shared by an ordinary `Border.Background` and retained `DrawingVisual`, including nested stop edits, opacity, relative and absolute mapping, pad/reflect/repeat spread, sRGB/scRGB interpolation, out-of-range stop clipping, duplicate-boundary hard transitions, inherited `DynamicResource` replacement, expression-preserving and current-value clones, deep freezing, and a compiled controllable `DoubleAnimation` clock;
- advanced clock parity for pause/resume publication, deterministic seek, `AutoReverse`, repeat/fill boundaries, base/current clone snapshots, animated freeze eligibility, composed additive clocks, replacement clocks, and removal;
- reusable compiled `UserControl` composition for the interactive gradient compatibility card;
- atomic command-list replacement and empty retained publication;
- stroke-aware `ContentBounds` and shape-aware point hit testing, including drawing and clip rounded-corner rejection.

Build or run with `-p:RPFBackend=WindowsWpf` for Microsoft WPF on Windows, or `-p:RPFBackend=Portable` for Portable RPF on Windows and Linux. Set `RPF_RETAINED_DRAWING_SCENARIO=full` or pass `--full` to execute every state transition automatically.

The source-backed validation wrapper under `validation/RetainedDrawingParitySample` keeps Windows and WSL2 intermediates isolated and documents the Windows WPF, Windows Portable RPF, WSL2 X11, and native Wayland launch commands. Focused Skia raster tests provide numeric pixel gates for clipping, duplicate stops, and near-black scRGB interpolation; the live four-host sample provides the matching state receipt and side-by-side visual comparison.

The [DynamicResource Freezable parity record](../../docs/validation/dynamic-resource-freezable-parity-2026-10-18/README.md) retains the Microsoft WPF oracle, four-host screenshots, focused coverage, and serial regression results for the compiled gradient resource scenario.

The [gradient animation-clock parity record](../../docs/validation/animation-clock-gradient-parity-2026-10-18/README.md) retains the native WPF timing oracle, the matching Windows WPF/Portable RPF and WSL2 X11/Wayland receipts, focused coverage, and full serial regression totals.

The [primitive geometry parity record](../../docs/validation/primitive-geometry-parity-2026-10-18/README.md) retains the native WPF oracle, matching Windows Portable and WSL2 receipts, focused TUnit coverage, and serial regression totals.

Two boundaries are deliberately distinct. General WPF retained APIs that Portable RPF does not yet expose—path/line geometry, drawing transforms, group opacity, radial/image/visual brushes, `DrawingGroup`, `ContainerVisual`, and mutable advanced pens—are pending compatibility work, not Windows-only features. `D3DImage`, HWND/`VisualTarget` hosting, Direct3D device sharing, Windows shell integration, COM/OLE, and Windows automation integration require Windows and are documented as Windows-only.
