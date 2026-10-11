# Media3D scene foundation

RPF's portable Media3D scene foundation provides managed transforms, rotations, cameras, meshes, models, materials, lights and typed collections. These resources use dependency properties and the shared `Animatable`/`Freezable` foundations for graph changes, copying, freezing and thread access. The implemented families remain **Partial**; this guide describes the managed scene slice, not complete WPF compatibility.

On Linux, strict Release builds pass with zero warnings and errors across .NET 8–11. All **eleven scene fixtures** and five brush/material-sharing fixtures pass per runtime within the full 794-test presentation suite. Windows/macOS scene execution and WPF behavior comparisons remain pending.

This foundation supports constructing and inspecting scene data. A desktop `Viewport3D` renderer, visual-tree ownership, native depth rendering, ray hit testing and 3D input require separate integration. Scene bounds or camera matrices alone do not produce a rendered viewport or establish pixel correctness.

## Implemented families

Most types use `System.Windows.Media.Media3D`; the two existing WPF collection namespaces are called out below.

| Family | Types and current behavior |
| --- | --- |
| Transforms | `GeneralTransform3D`, `Transform3D`, `AffineTransform3D`, `MatrixTransform3D`, `TranslateTransform3D`, `ScaleTransform3D`, `RotateTransform3D`, `Transform3DGroup`: dependency-property values, centered operations, ordered composition, inverse evaluation and axis-aligned bounds. |
| Rotations | `Rotation3D`, `AxisAngleRotation3D`, `QuaternionRotation3D`: shared rotation resources with degree-based axis/angle or quaternion values. |
| Cameras | `Camera`, `ProjectionCamera`, `PerspectiveCamera`, `OrthographicCamera`, `MatrixCamera`: retained view settings and internal double-precision view/projection preparation. |
| Geometry and models | `Geometry3D`, `MeshGeometry3D`, `Model3D`, `GeometryModel3D`, `Model3DGroup`: retained mesh data, front/back material references, shared model graphs, transforms and bounds. |
| Materials | `Material`, `DiffuseMaterial`, `SpecularMaterial`, `EmissiveMaterial`, `MaterialGroup`: retained brush/color settings and ordered child materials. These data contracts do not establish rendered lighting behavior. |
| Lights | `Light`, `AmbientLight`, `DirectionalLight`, `PointLightBase`, `PointLight`, `SpotLight`: color, direction, position, range, attenuation and cone settings. |
| Collections | `Point3DCollection`, `Vector3DCollection`, `Transform3DCollection`, `Model3DCollection`, `MaterialCollection`; `System.Windows.Media.PointCollection` and `System.Windows.Media.Int32Collection`: indexed mutation, enumeration, cloning and freezing. |

The [mathematical foundation](media3d-mathematics.md) supplies the public double-precision value types. Numeric/point collections derive from `Freezable`; collections of transforms, models and materials derive from `Animatable` and track their Freezable children. Enumeration detects collection changes and checks resource read access.

The C# examples below exercise the managed APIs. Automatic XAML content rules, converters and serializers for the scene families are not promised by this slice. The already published value-type converters have their own scope in the mathematics guide.

## Transform order and centers

Matrices use row vectors. Children of `Transform3DGroup` apply in collection order: scaling followed by translation scales the source point before adding the translation. Axis-angle values use degrees. `ScaleTransform3D` and `RotateTransform3D` retain their center coordinates.

```csharp
using System.Windows.Media.Media3D;

var transform = new Transform3DGroup();
transform.Children.Add(new ScaleTransform3D(2, 3, 4));
transform.Children.Add(new TranslateTransform3D(10, 20, 30));

Point3D result = transform.Transform(new Point3D(1, 2, 3));
// (12, 26, 42)

var centered = new ScaleTransform3D(2, 2, 2, 1, 0, 0);
Point3D fixedCenter = centered.Transform(new Point3D(1, 0, 0));
// (1, 0, 0)
```

`Transform3D.Identity` and `Rotation3D.Identity` are shared frozen resources. `Inverse` returns null for a matrix that cannot be inverted. Ordinary point and bounds transformation requires affine coordinates; a projective `MatrixTransform3D` does not provide affine bounds. Use `Point4D` when retaining homogeneous coordinates. The published mathematics guide records the pending Windows comparison for nonaffine `Point3D` behavior.

Recursive transform groups may exist as mutable resource graphs, but evaluating a cyclic group throws `InvalidOperationException`. Mutable graph cloning preserves its shared identities and cycles; freezing a forward cycle is rejected by the common Freezable foundation.

## Meshes, shared models and materials

A `MeshGeometry3D` retains positions, normals, texture coordinates and triangle indices. Positions/normals use 3D collections, texture coordinates use `PointCollection`, and indices use `Int32Collection`. Mesh storage does not validate the complete topology or generate missing normals. A future renderer must validate index triples, attribute counts and finite data before upload.

A model, mesh, material or transform may be shared by several resource owners. This differs from visual-tree parenting: assigning a shared mesh to two models does not give that mesh a single visual parent.

```csharp
using System.Windows.Media;
using System.Windows.Media.Media3D;

var mesh = new MeshGeometry3D
{
    Positions = new Point3DCollection
    {
        new Point3D(0, 0, 0),
        new Point3D(1, 0, 0),
        new Point3D(0, 1, 0),
    },
    TriangleIndices = new Int32Collection { 0, 1, 2 },
};
var material = new DiffuseMaterial(new SolidColorBrush(Colors.CornflowerBlue));
var left = new GeometryModel3D(mesh, material);
var right = new GeometryModel3D(mesh, material)
{
    Transform = new TranslateTransform3D(2, 0, 0),
};
var scene = new Model3DGroup();
scene.Children.Add(left);
scene.Children.Add(right);

mesh.Positions[1] = new Point3D(2, 0, 0);
// Both models refer to the edited geometry.
Rect3D bounds = scene.Bounds;
```

`GeometryModel3D.Material` and `BackMaterial` retain separate references. Diffuse materials retain `Brush`, `Color` and `AmbientColor`; specular materials retain `Brush`, `Color` and `SpecularPower`; emissive materials retain `Brush` and `Color`. `MaterialGroup.Children` preserves order. Retained paint participates in the same Freezable graph through the real brush foundation. Gradient/image/video paint, texture upload and material rendering compatibility are separate work.

## Defaults, changes and graph copies

Mesh collection properties and the three group `Children` properties return per-owner mutable empty collections through both their CLR wrapper and direct `GetValue`. Reading the default does not create a local assignment. Its first edit promotes that same collection to a local value. Replacing or clearing the property detaches the previous default's owner edge and promotion subscription; clearing establishes a fresh per-owner empty default.

```csharp
var mesh = new MeshGeometry3D();
Point3DCollection positions = mesh.Positions;
// ReferenceEquals(mesh.GetValue(MeshGeometry3D.PositionsProperty), positions) is true.
// mesh.ReadLocalValue(MeshGeometry3D.PositionsProperty) is DependencyProperty.UnsetValue.

positions.Add(new Point3D(1, 2, 3));
// ReadLocalValue now returns that same collection.

mesh.ClearValue(MeshGeometry3D.PositionsProperty);
// mesh.Positions is a fresh empty default; editing positions no longer changes mesh.
```

Property metadata uses frozen empty collections for safe shared defaults; owners retain their independently editable defaults. This support is specific to these scene properties and does not introduce a general WPF default-value factory service.

`Changed` propagates through tracked child resources to their owners. Replacing a child removes the old ownership edge. Reverse ownership and default-promotion callbacks do not keep a discarded owner alive when a child remains reachable. Shared descendant changes invalidate affected model/mesh bounds.

Typed `Clone()` copies base values into a mutable graph; `CloneCurrentValue()` copies current values. The four graph-copy paths preserve sharing within the copy, so two copied models that shared one source mesh still share one copied mesh. Mutable copies do not retain the source's mutable mesh or paint. Frozen-copy paths may reuse already frozen children. Unedited observed collection defaults remain defaults in a copy rather than becoming local assignments.

Use `CanFreeze` before calling `Freeze()`. A successful freeze makes the tracked graph immutable and permits foreign-thread reads; mutable resources must be read and edited on their owning dispatcher. Animation state, forward cycles or retained non-Freezable dependency objects can prevent freezing. Frozen getters do not populate mutable bounds caches. A mutable clone is the editing path after freezing. See [Freezable behavior and limits](freezable.md) for clone modes, observer retirement and preparation failure boundaries.

## Bounds

`MeshGeometry3D.Bounds` unions all retained positions, including positions not referenced by triangle indices. `GeometryModel3D.Bounds` applies its model transform to geometry bounds. A model group unions its child model bounds and then applies its own transform. Lights have empty bounds.

Transformed bounds union the eight corners of the source axis-aligned box. They are conservative bounds, not triangle visibility, clipping or picking results. Mutable models and meshes cache bounds until a graph change invalidates them; frozen reads avoid changing their cache state. Cyclic model evaluation throws rather than recursing indefinitely. Nonaffine bounds transforms are rejected.

## Camera conventions and limits

Projection camera defaults are position `(0, 0, 0)`, look direction `(0, 0, -1)`, up direction `(0, 1, 0)`, near distance `0.125` and positive-infinite far distance. Perspective defaults to a **horizontal** 45-degree field of view; orthographic defaults to width `2`. These are the implemented defaults, with exhaustive Windows default/validation comparison still pending.

```csharp
var camera = new PerspectiveCamera(
    new Point3D(0, 0, 10),
    new Vector3D(0, 0, -1),
    new Vector3D(0, 1, 0),
    60)
{
    NearPlaneDistance = 0.1,
    FarPlaneDistance = 100,
};
```

Internal preparation uses doubles, row vectors, right-handed view coordinates with forward along negative Z, and backend depth from zero to one. It applies the inverse of `Camera.Transform` before the view matrix. `MatrixCamera` retains explicit view/projection matrices. Matrix preparation is an internal scene seam, not a new public rendering API.

Projection preparation rejects a nonpositive/nonfinite aspect ratio, degenerate orientation, invalid clip distances and invalid field of view or width. Storing a property value does not validate every later preparation condition. A noninvertible/nonfinite camera transform also prevents preparation.

Perspective preparation handles an infinite far plane analytically. Orthographic preparation currently requires a finite far distance, even though the retained default is infinite. Set a finite value for this preparation path; selecting a scene-dependent finite orthographic clip distance belongs to future viewport integration. The current positive-near restriction and nonfinite/degenerate edge behavior still need a public Windows runtime oracle.

## Validation checkpoint and remaining work

The **2026-10-14** isolated Linux checkpoint records:

| Check | Result | Scope |
| --- | --- | --- |
| Strict Release build | **0 warnings, 0 errors**, each `net8.0`–`net11.0` | Production and fixture compilation. |
| Scene fixtures | **11/11 passed per runtime** | Analytical transforms/cameras, resource bounds changes, defaults/promotion, graph copies, frozen/thread access, collection versioning, weak lifetime and cycles. |
| Brush/material sharing fixtures | **5/5 passed per runtime** | Paint ownership, graph copying/freezing and descendant changes. |
| Full dependency closure | **94 WindowsBase, 794 presentation and 131 Skia tests passed per runtime** | Integrated scene, brush and animation contracts; raster assertions belong to the 2D brush tests. |

Validation ran locally on Linux on 14 October 2026. Logs remain ignored local paths
under `artifacts/scene-gate`, `artifacts/brush-foundation-publish` and
`artifacts/scene-foundation-publish`. A scene fixture passing does not establish
native viewport pixels or untested operating-system behavior.

Windows/macOS scene execution, public WPF behavior comparisons, full scene XAML conversion/serialization, animation coverage, native resources, renderer integration, synchronous picking, `Visual3D`/`UIElement3D` ownership/input, transparency, textures and accessibility remain separate gates. No performance result, pixel correctness, Windows parity or **Complete** inventory classification follows from this foundation.

## Independent provenance

The conceptual reference is [viewport-lib 0.22.0 pinned at `5e500d6c6231ffe37b2a7b5e89b4f27c2a594610`](https://github.com/grimandgreedy/viewport-lib/tree/5e500d6c6231ffe37b2a7b5e89b4f27c2a594610), dated 2026-09-12. The separate conceptual handoff discusses conventional separation of CPU scene data, resource identity, preparation, rendering and picking. Its repository declares GPL-3.0-only; implementation code, shaders, assets, fonts and reference golden images were not imported into this scene foundation.

The implementation authors and root worked from independently written conceptual notes and public WPF reference DLL metadata/XML, not the guide implementation or Microsoft implementation source. The public contract evidence used `Microsoft.WindowsDesktop.App.Ref` **11.0.0-rc.1.26425.128**. Transform/camera calculations and analytical fixtures were independently authored from elementary mathematics. The pinned guide is conceptual provenance, not runtime dependency, source translation, performance baseline or compatibility evidence.
