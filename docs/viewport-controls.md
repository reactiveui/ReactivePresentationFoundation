# Portable Viewport3D controls

The portable `System.Windows.Controls.Viewport3D` is **Partial**. It provides real `ModelVisual3D` ownership, camera-projected managed picking, scoped declarative scene compilation and a managed software renderer (`RPF.Viewport`, see the [Viewport3D guide](native-viewport.md)). Mutable controls/visuals remain owned by their UI thread. Portable executables register the provider automatically; there is no native renderer to deploy.

Final child integration passes 813 presentation tests on each of Linux .NET 8–11 and 226 SDK/compiler tests on each of .NET 10/11, with zero warnings, errors or skips. The SDK checks include three actual emitted-C# compile/execute scene cases. The validation receipt records these final ChildrenProperty/IAddChild results alongside the actual post-child Skia/adapter refresh and strict platform builds; earlier phases remain separately identified. The [actual declaration audit](validation/viewport-declarations/README.md) verifies the child property/interface but retains automation and inherited-interface gaps.

The rasterizer is managed code, so `tests/RPF.Viewport.Tests` checks known depth and color pixels, clipping, lighting, textures, camera-only updates, handle epochs, budgets, thread rules and context destruction on every target framework without graphics hardware. The older [runtime receipt](validation/viewport-runtime/README.md) describes the previous native wgpu renderer. It is kept as history and does not describe the current renderer.

| Work | Evidence and phase |
| --- | --- |
| Final managed child integration | 813 presentation scenarios pass on each of .NET 8–11; nine child runtime cases are included |
| Final SDK/compiler child integration | 226 scenarios pass on each of .NET 10/11; three generated-scene compile/execute checks are included |
| Managed rasterizer tests | Known-pixel, clipping, lighting, texture and lifetime checks run on every target framework without a GPU |
| Final managed viewport adapter | 20 scenarios pass on each of .NET 8–11 after the child repair, with zero warnings/errors/skips |
| Final Skia wrapper/cache and lifetime integration | 148 scenarios pass on each of .NET 8–11 after the child repair, with zero warnings/errors/skips; the earlier 147-case wrapper run is historical |
| Final platform host compilation | Strict builds pass on each of .NET 8–11; this is compilation evidence rather than a native-window/platform execution result |
| Declared metadata | Actual .NET 10 audit verifies ChildrenProperty and IAddChild; automation-peer override and four inherited framework interfaces remain missing |
| Deployment and platform scope | Managed provider registered by the SDK; rendering runs on the CPU, with no native library to deploy. Windows and macOS execution of the full window path is separate |

Earlier native or performance-functional fixtures preceding the callback-fence repairs are historical baseline phases, not measurements of this final adapter revision. This publication makes no viewport performance, hardware-GPU or WPF pixel/behavior parity claim.

## Build a scene in C#

Create and mutate the viewport, visual tree and mutable scene resources on their owning UI thread. `Viewport3D` participates in ordinary layout; a scene's model bounds do not determine its desired layout size. Give the control an explicit size or let its parent allocate one.

This example creates an opaque, lit triangle using the implemented scene contracts:

```csharp
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

var mesh = new MeshGeometry3D
{
    Positions = new Point3DCollection
    {
        new Point3D(-1, -1, 0),
        new Point3D(1, -1, 0),
        new Point3D(0, 1, 0),
    },
    Normals = new Vector3DCollection
    {
        new Vector3D(0, 0, 1),
        new Vector3D(0, 0, 1),
        new Vector3D(0, 0, 1),
    },
    TriangleIndices = new Int32Collection { 0, 1, 2 },
};
var paint = new DiffuseMaterial(
    new SolidColorBrush(Color.FromRgb(51, 102, 153)));
var model = new GeometryModel3D(mesh, paint) { BackMaterial = paint };
var scene = new Model3DGroup();
scene.Children.Add(new AmbientLight(Color.FromRgb(64, 64, 64)));
scene.Children.Add(new DirectionalLight(
    Color.FromRgb(255, 255, 255), new Vector3D(0, 0, -1)));
scene.Children.Add(model);

var rootVisual = new ModelVisual3D { Content = scene };
var viewport = new Viewport3D
{
    Width = 320,
    Height = 240,
    Camera = new PerspectiveCamera(
        new Point3D(0, 0, 5),
        new Vector3D(0, 0, -1),
        new Vector3D(0, 1, 0),
        45)
    {
        NearPlaneDistance = 0.1,
        FarPlaneDistance = 100,
    },
};
viewport.Children.Add(rootVisual);
```

Assign `viewport` to a `Window` or `UserControl` content property, or add it to a layout panel. `Camera` accepts the implemented `PerspectiveCamera`, `OrthographicCamera` and `MatrixCamera` contracts. Cameras, model resources and transforms retain the independent row-vector Media3D mathematics; native preparation requires finite supported matrices and does not imply unlimited GPU precision.

`Viewport3D.Children` is a per-control `Visual3DCollection` exposed through the genuine read-only `ChildrenProperty`. `GetValue(Viewport3D.ChildrenProperty)` returns the same collection as the getter and the owned bridge; the property itself cannot be replaced or cleared through ordinary dependency-property mutation. Edit its contents instead. Its members are actual 3D visual nodes, and each visual has one parent. Nested `ModelVisual3D.Children` works the same way. Remove a child from its current collection before attaching it elsewhere. `ModelVisual3D.Content` accepts a `Model3D` resource; models, meshes, materials and transforms can be shared by several visuals. Freezable scene resources support clone/freeze semantics, while the mutable visual tree remains thread-affine.

The control explicitly implements `System.Windows.Markup.IAddChild`. `AddChild` accepts actual `Visual3D` nodes through the same `Children` collection and enforces the same one-parent/owner-thread rules. `AddText` ignores whitespace and rejects non-whitespace text. Null child/text input is rejected. This is real markup child ownership, rather than an interface-only declaration:

```csharp
using System.Windows.Markup;

var addedVisual = new ModelVisual3D { Content = scene };
((IAddChild)viewport).AddChild(addedVisual);
```

The control owns one `Viewport3DVisual` bridge. `VisualTreeHelper.GetParent(rootVisual)` returns that bridge, and the bridge's parent is the control. A model resource is not a visual child. This distinction matters when traversing the tree or moving visual nodes.

## Select and own the optional renderer

The optional managed provider is `RPF.Viewport.SoftwareViewportProvider`. Constructing it, or reading its initial diagnostics, does not start a native device or native client thread. Rendering requests start its provider-owned actor lazily; the UI thread prepares the scene and obtains available immutable frames without waiting for GPU completion.

The current `SkiaVisualRenderer` first reads its explicit `ViewportFrameProvider` property, then falls back to `ViewportServices.Provider`. Register an application-owned provider before rendering starts. A custom host can set the renderer property explicitly to override that fallback; automatic provider creation and SDK wiring remain pending. The following example keeps provider ownership scoped to the host's render/event loop:

```csharp
using RPF.Presentation;
using RPF.Viewport;
using RPF.Wpf.Skia;

using var provider = new SoftwareViewportProvider();
var renderer = new SkiaVisualRenderer();
ViewportServices.Provider = provider;
renderer.ViewportFrameProvider = ViewportServices.Provider;

try
{
    // Run the owning host's render/event loop with this renderer.
}
finally
{
    renderer.ViewportFrameProvider = null;
    if (ReferenceEquals(ViewportServices.Provider, provider))
    {
        ViewportServices.Provider = null;
    }
}
```

Keep the provider alive until its host has stopped requesting frames. Disposal starts asynchronous retirement; independently retained frames remain valid until their own leases are disposed. A renderer with a nonempty viewport and neither an explicit nor a registered provider reports `PlatformNotSupportedException`. A temporarily unavailable frame returns no new image and does not make synchronous picking dependent on native rendering.

Hiding or detaching the control retires its target. Hosts that directly own a `Viewport3DVisual` can call `ViewportRendering.RetireTarget(visual)` when its target is no longer used. Shared native resources are retained while another active owner still needs them; target retirement does not transfer ownership of a visual tree to another thread. The current Skia path holds one copied image per weak viewport source, releases old copies on replacement or target retirement, and avoids retaining discarded scene wrappers.

The provider is entirely managed and needs no native library.

## Run the genuine desktop probe

The [standalone desktop tool](../tools/ViewportDesktopProbe/README.md) registers an application-owned viewport provider and shows a real Window containing this control.

The [older Linux run](validation/viewport-desktop/README.md) on Xvfb preserves window PNGs from the previous native renderer. It is history and does not describe the managed renderer.

## Pick geometry synchronously

Picking runs through the managed scene, independently of the optional GPU provider. Query a `Visual3D` subtree with a ray expressed in that query root's coordinate space:

```csharp
using System.Windows.Media;
using System.Windows.Media.Media3D;

RayMeshGeometry3DHitTestResult? nearest = null;
VisualTreeHelper.HitTest(
    rootVisual,
    null,
    result =>
    {
        if (result is RayMeshGeometry3DHitTestResult meshHit)
        {
            nearest = meshHit;
            return HitTestResultBehavior.Stop;
        }

        return HitTestResultBehavior.Continue;
    },
    new RayHitTestParameters(
        new Point3D(0, 0, 5), new Vector3D(0, 0, -1)));
```

Results arrive nearest first. `VisualHit` identifies the owning 3D visual; `ModelHit` and `MeshHit` identify its resources. `PointHit` is mesh-local, `DistanceToRayOrigin` is measured in query-root coordinates, and the vertex indices/weights describe the intersected triangle. A supplied direction need not be a unit vector; invalid or zero directions produce no hits.

For an arranged viewport, a point query projects through its camera:

```csharp
using System.Windows;

var result = VisualTreeHelper.HitTest(viewport, new Point(160, 120));
if (result is RayMeshGeometry3DHitTestResult meshHit)
{
    var selectedModel = meshHit.ModelHit;
}
```

Use coordinates local to the queried visual, in layout units. Standalone controls must be measured and arranged before camera-projected point queries. Managed picking observes model/visual transforms and front/back material presence. It queries triangles rather than sampled image pixels; it does not provide transparent-texture alpha picking or general WPF 3D input behavior. Singular, nonfinite or unsupported mesh transforms yield no usable intersection, and cyclic model graphs are rejected. `UIElement3D`, interactive 2D controls embedded in 3D, and complete routed 3D input remain unsupported.

## Current rendering and XAML limits

The managed native preparation supports indexed mesh geometry, depth, front/back materials, implemented camera/light types and solid-color material responses. Material groups retain the declared order, including repeated and nested layers. Additive-only emissive and specular surfaces contribute color without adding alpha or writing depth. As in WPF, scene submission order matters: an opaque surface drawn later can overwrite an earlier additive contribution even when the opaque surface is farther away. Unsupported material forms report errors.

Material opacity and transparent material layers are unsupported: solid brush opacity and participating material color alpha must be fully opaque. Applying 2D opacity when composing a completed viewport image is separate from transparent surfaces inside its 3D scene. The native engine's opaque texture capability does not yet establish managed WPF texture-brush snapshot support. Native world/view transforms must be finite, invertible and affine, and the projection must be finite.

The final child-phase SDK/compiler suite passes 226 cases on .NET 10 and 11. Three compile and execute the actual emitted C# against the runtime contracts, exercising cameras, a lit cube, typed parent mapping, static resource sharing, names, transforms and child-property ownership. This verifies the scoped compiler path; it does not establish automatic native provider creation or native payload deployment in released SDK packages.

Full 3D brush support, transparent material rendering, arbitrary or repeated material-group responses, complete routed 3D input, shared UIElement/Visual3D animation storage and Windows behavior comparisons remain pending. The compiler retains diagnostics for unsupported scene bindings, dynamic resources, animations, names in scene templates and remaining scalar/object conversion forms. The actual declared metadata audit still lacks the protected OnCreateAutomationPeer override and inherited System.ComponentModel.ISupportInitialize, System.Windows.IFrameworkInputElement, System.Windows.Markup.IQueryAmbient and System.Windows.Media.Animation.IAnimatable interfaces. No automation or broad interface stubs are supplied by this feature. Declared matches, headless tests and software-native pixel checks do not establish complete WPF 3D compatibility.

## Licenses

The RPF rasterizer is MIT-licensed managed code with no third-party native dependency.
