# Viewport3D

[Docs](../README.md) > [Controls](README.md) > Viewport3D

**In one line:** A `Viewport3D` shows a 3D scene, built from a camera, lights and shapes, inside your layout.

## Show one triangle

```xml
<Viewport3D x:Name="Scene" Height="300" Width="300">
    <Viewport3D.Camera>
        <PerspectiveCamera Position="0,0,4" LookDirection="0,0,-1" />
    </Viewport3D.Camera>

    <ModelVisual3D>
        <ModelVisual3D.Content>
            <DirectionalLight Direction="0,0,-1" />
        </ModelVisual3D.Content>
    </ModelVisual3D>

    <ModelVisual3D>
        <ModelVisual3D.Content>
            <GeometryModel3D>
                <GeometryModel3D.Geometry>
                    <MeshGeometry3D Positions="-1,-1,0 1,-1,0 0,1,0" TriangleIndices="0 1 2" />
                </GeometryModel3D.Geometry>
                <GeometryModel3D.Material>
                    <DiffuseMaterial Brush="SteelBlue" />
                </GeometryModel3D.Material>
            </GeometryModel3D>
        </ModelVisual3D.Content>
    </ModelVisual3D>
</Viewport3D>
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    viewport["Viewport3D"]:::view
    camera(["Camera: where you look from"]):::neutral
    children["Children: the 3D objects"]:::neutral
    light(["ModelVisual3D with a light"]):::neutral
    shape["ModelVisual3D with a GeometryModel3D"]:::neutral
    mesh(["Geometry: the triangles"]):::neutral
    material(["Material: how the surface looks"]):::neutral
    viewport --> camera
    viewport --> children
    children --> light
    children --> shape
    shape --> mesh
    shape --> material
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

The camera is the point you look from. A mesh is a shape made of triangles. A material describes how a surface looks. Opaque means you cannot see through it.

> [!WARNING]
> **Watch out: give it a size.** Set a size, or put the control in a panel that gives it one. The size of the 3D shapes does not set it.

> [!IMPORTANT]
> **Limit: solid, opaque materials only.** On the Portable backend, a material must use a fully opaque `SolidColorBrush`. A gradient brush, an image brush or a see-through color raises an error.

## Decide whether to use it

WPF 3D dates from the first WPF versions and gets little new development. It suits small scenes, such as a rotating model or a simple chart. RPF supports `Viewport3D` because WPF has it.

> [!TIP]
> For games or large 3D scenes, use a **dedicated 3D engine**.

## Move the camera

```csharp
using System.Windows.Media.Media3D;

if (Scene.Camera is PerspectiveCamera camera)
{
    camera.Position = new Point3D(0, 0, 6);
}
```

## Add and remove objects

`Children` holds the 3D objects. Each object can have only one parent.

```csharp
using System.Windows.Media;

var extra = new ModelVisual3D { Content = new AmbientLight(Colors.Gray) };
Scene.Children.Add(extra);
Scene.Children.Remove(extra);
```

## Find what the user clicked

`VisualTreeHelper.HitTest` does [hit testing](../graphics/drawings-and-visuals.md) on the scene.

```csharp
using System.Windows.Input;

private void OnSceneMouseDown(object sender, MouseButtonEventArgs e)
{
    HitTestResult? hit = VisualTreeHelper.HitTest(Scene, e.GetPosition(Scene));
    if (hit is RayMeshGeometry3DHitTestResult mesh)
    {
        Title = $"Hit at {mesh.PointHit}";
    }
}
```

Subscribe with `Scene.MouseDown += OnSceneMouseDown;` in the constructor.

## Look up the members you use most

| Member | What it does |
| --- | --- |
| `Camera` | The point of view: `PerspectiveCamera`, `OrthographicCamera` or `MatrixCamera`. |
| `Children` | The 3D objects, lights and models. |
| `ClipToBounds` | Cuts off drawing at the edges. |

## Observe the scene reactively

This example shows the type of the camera in the window title.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls;

IDisposable camera = Scene.ObserveCamera()
    .Subscribe(value => Title = value?.GetType().Name ?? "No camera");
Closed += (_, _) => camera.Dispose();
```

This reports a new camera object, not a moved one. `ObserveChildren()` watches the collection property.

## Go deeper

The type is [`Viewport3D`](../reference/system-windows-controls.md). The [Portable backend](../getting-started/backends-and-platforms.md) draws it with the `RPF.Viewport` package.

### How it works

1. `Viewport3D` holds one private `Viewport3DVisual`, which owns `Camera` and `Children`.
2. At paint time, RPF turns the scene into a snapshot at the screen's pixel size.
3. A background thread draws the snapshot on the processor.
4. The finished image goes into the window. The UI thread does not wait for it.

The image can lag one frame behind a fast change. A drawing error is thrown on the UI thread at the next paint.

Measure returns a size of zero, which is why the control needs a size from you or its parent.

### Every option

| Member | Type | Default |
| --- | --- | --- |
| `Camera` | `Camera` | a `PerspectiveCamera` |
| `Children` | `Visual3DCollection`, read-only | empty |

### Exceptions and edge cases

| Case | What happens |
| --- | --- |
| A child that is not a `Visual3D` | `ArgumentException` |
| A gradient or image brush, or a see-through color | `NotSupportedException` when drawn |
| A material type other than diffuse, specular, emissive or a group | `NotSupportedException` when drawn |
| A world or view transform that cannot be inverted | `NotSupportedException` when drawn |
| 3D support is left out of the build | `PlatformNotSupportedException` when drawn |
| More than 32 viewports in use at once | `InvalidOperationException` |
| Wider or taller than 4,096 screen pixels | The scene fails to draw. |
| `Visibility` is not `Visible`, or the control leaves the tree | RPF releases the drawing target. |

Call every member on the UI thread.

### Extend or replace it

`RPF.Presentation.ViewportServices.Provider` takes an `IViewportFrameProvider`. Set it before your first window opens to draw scenes with your own renderer.

The SDK adds `RPF.Viewport` by default. Set the [MSBuild property](../getting-started/project-options.md) `RPFEnableViewport3D` to `false` to leave it out.

### Differences from WPF

- The processor draws the scene, not the graphics card. Large scenes can be slow.
- Materials accept only opaque solid colors. To put controls or images on a surface, use `Viewport2DVisual3D`.
- See-through surfaces are not sorted by distance. Edges are not smoothed.

### Source

- `src/RPF.PresentationFramework/Controls/Viewport3D.cs`
- `src/RPF.PresentationCore/Media3D/SceneMaterialPreparation.cs`
- `src/RPF.PresentationCore/Viewport3D/ViewportSceneSource.cs`
- `src/RPF.Viewport/SoftwareViewportProvider.cs`

## See also

- [3D graphics](../graphics/3d.md) explains cameras, shapes, lights and materials.
- [Shapes](../graphics/shapes.md) for flat drawing.
