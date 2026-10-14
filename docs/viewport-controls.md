# Portable Viewport3D controls

The portable `System.Windows.Controls.Viewport3D` is **Partial**. It provides real `ModelVisual3D` ownership, camera-projected managed picking, scoped declarative scene compilation and an optional persistent Rust renderer. Mutable controls/visuals remain owned by their UI thread. Native rendering is explicitly opt-in; automatic SDK provider registration and native RID payload inclusion remain pending.

Final child integration passes 813 presentation tests on each of Linux .NET 8–11 and 226 SDK/compiler tests on each of .NET 10/11, with zero warnings, errors or skips. The SDK checks include three actual emitted-C# compile/execute scene cases. The [validation receipt](validation/viewport-declarations/validation.json) records these final ChildrenProperty/IAddChild results alongside the actual post-child Skia/adapter refresh and strict platform builds; earlier phases remain separately identified. The [actual declaration audit](validation/viewport-declarations/README.md) verifies the child property/interface but retains automation and inherited-interface gaps.

The [final runtime receipt](validation/viewport-runtime/README.md) records Skia/adapter/platform checks and the latest real managed/native correctness probe. That probe passes on Linux .NET 10 with a Vulkan software device (`Backend = 1`, `DeviceKind = 4`). It checks known center/corner depth pixels, a camera-moved image with unchanged mesh-upload bytes, the first image after provider disposal, and eventual drain to zero native client actors after releasing independent leases. Its diagnostic counters report two submitted/rendered frames, 216 uploaded mesh bytes and 171,304 native resident bytes. Those counters describe this correctness fixture; they are not application memory, throughput or FPS measurements and establish no performance improvement.

| Work | Evidence and phase |
| --- | --- |
| Final managed child integration | 813 presentation scenarios pass on each of .NET 8–11; nine child runtime cases are included |
| Final SDK/compiler child integration | 226 scenarios pass on each of .NET 10/11; three generated-scene compile/execute checks are included |
| Latest real native correctness probe | Linux .NET 10 passes with software Vulkan, checked depth/camera pixels and frame/disposal lifetime |
| Final managed viewport adapter | 20 scenarios pass on each of .NET 8–11 after the child repair, with zero warnings/errors/skips |
| Final Skia wrapper/cache and lifetime integration | 148 scenarios pass on each of .NET 8–11 after the child repair, with zero warnings/errors/skips; the earlier 147-case wrapper run is historical |
| Final platform host compilation | Strict builds pass on each of .NET 8–11; this is compilation evidence rather than a native-window/platform execution result |
| Declared metadata | Actual .NET 10 audit verifies ChildrenProperty and IAddChild; automation-peer override and four inherited framework interfaces remain missing |
| Deployment and platform scope | Manual optional provider registration; automatic SDK provider/RID payloads, hardware rendering and Windows/macOS execution remain pending |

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

The optional managed provider is `RPF.Viewport.Rust.RustViewportProvider`. Constructing it, or reading its initial diagnostics, does not start a native device or native client thread. Rendering requests start its provider-owned actor lazily; the UI thread prepares the scene and obtains available immutable frames without waiting for GPU completion.

The current `SkiaVisualRenderer` first reads its explicit `ViewportFrameProvider` property, then falls back to `ViewportServices.Provider`. Register an application-owned provider before rendering starts. A custom host can set the renderer property explicitly to override that fallback; automatic provider creation and SDK wiring remain pending. The following example keeps provider ownership scoped to the host's render/event loop:

```csharp
using RPF.Presentation;
using RPF.Viewport.Rust;
using RPF.Wpf.Skia;

using var provider = new RustViewportProvider();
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

The provider needs the matching native library: `librpf_viewport_native.so` on Linux, `rpf_viewport_native.dll` on Windows, or `librpf_viewport_native.dylib` on macOS. The resolver checks the known library beside its managed assembly, then allows normal runtime-asset resolution. Automatic SDK registration, native RID payload inclusion and platform execution remain separate pending integration work. Merely referencing the managed provider does not establish a complete deployment.

## Run the genuine desktop probe

The [standalone desktop tool](../tools/ViewportDesktopProbe/README.md) explicitly initializes the Rust host, registers an application-owned viewport provider and shows a real Window containing this control. Its README explains native/managed deployment and bounded capture acknowledgment.

The [stable final Linux .NET 10 run](validation/viewport-desktop/README.md) on Xvfb/software Vulkan preserves two actual X11 window PNGs and two same-tree Skia PNGs against the final Application owner guard. It checks depth/camera pixels, exact nearest-model CPU picking, real close, held-image survival and zero remaining native client threads. Camera-only motion leaves this quad fixture's 304-byte geometry-upload sample unchanged; the earlier triangle probe's 216 bytes remain separate. A frozen BCL C# capture fixture reproduces the checks without Python, preserving the earlier run1 and rejected source-drift attempt as separate history. These observations establish no FPS, hardware/platform, physical input, WPF parity or automatic SDK/RID deployment result.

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

The managed native preparation supports indexed mesh geometry, depth, front/back materials, implemented camera/light types and opaque solid-color material responses. A material group supports at most three canonical responses ordered diffuse, specular, emissive without repeating a kind. Unsupported material forms report errors.

Material opacity and transparent material layers are unsupported: solid brush opacity and participating material color alpha must be fully opaque. Applying 2D opacity when composing a completed viewport image is separate from transparent surfaces inside its 3D scene. The native engine's opaque texture capability does not yet establish managed WPF texture-brush snapshot support. Native world/view transforms must be finite, invertible and affine, and the projection must be finite.

The final child-phase SDK/compiler suite passes 226 cases on .NET 10 and 11. Three compile and execute the actual emitted C# against the runtime contracts, exercising cameras, a lit cube, typed parent mapping, static resource sharing, names, transforms and child-property ownership. This verifies the scoped compiler path; it does not establish automatic native provider creation or native payload deployment in released SDK packages.

Full 3D brush support, transparent material rendering, arbitrary or repeated material-group responses, complete routed 3D input, shared UIElement/Visual3D animation storage and Windows behavior comparisons remain pending. The compiler retains diagnostics for unsupported scene bindings, dynamic resources, animations, names in scene templates and remaining scalar/object conversion forms. The actual declared metadata audit still lacks the protected OnCreateAutomationPeer override and inherited System.ComponentModel.ISupportInitialize, System.Windows.IFrameworkInputElement, System.Windows.Markup.IQueryAmbient and System.Windows.Media.Animation.IAnimatable interfaces. No automation or broad interface stubs are supplied by this feature. Declared matches, headless tests and software-native pixel checks do not establish complete WPF 3D compatibility.

## Native dependency licenses

The independently authored RPF viewport engine and shader are MIT-licensed. Its native Cargo manifest pins `wgpu` 27.0.1, `bytemuck` 1.24.0 and `pollster` 0.4.0. The recorded dependency metadata declares `wgpu` and its inspected core/HAL/shader components under MIT or Apache-2.0; `bytemuck` offers Zlib, Apache-2.0 or MIT; and `pollster` declares Apache-2.0/MIT. Vulkan/Metal/DX12 and platform drivers retain their own distribution terms.

The [dependency inventory](../native/rpf-viewport-native/dependency-inventory.json) records inspected package declarations and explicitly identifies unavailable manifests. It is not a completed target-specific redistribution audit. Include the required dependency notices for the actual native payloads you distribute; RPF's license does not replace those licenses.
