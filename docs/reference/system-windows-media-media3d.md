# System.Windows.Media.Media3D

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media.Media3D

`System.Windows.Media.Media3D` holds the types for 3D scenes. You describe shapes, materials, lights and a camera. The `Viewport3D` element shows them.

The [3D graphics](../graphics/3d.md) guide teaches the parts of a scene. See also [Viewport3D](../controls/viewport-3d.md). WPF 3D is an older feature. For a game or a large scene, use a dedicated 3D engine. Members that follow a common naming pattern are explained in [member conventions](member-conventions.md).

> [!IMPORTANT]
> **Limit: simple rendering only.** On the `Portable` backend, the renderer runs on the processor. Materials must use solid colors or a hosted 2D element. See the [3D limits](../graphics/3d.md#limits).

## Items in the scene

A visual is one item placed in the scene.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Visual3D` | abstract class | Is the base for scene items. | `Transform`, `BeginAnimation`, `TransformToAncestor` |
| `ModelVisual3D` | class | Holds a model and child items. | `Content`, `Children`, `Transform` |
| `Visual3DCollection` | class | Holds child items. | `Add`, `Remove`, `Count`, indexer |
| `ContainerUIElement3D` | class | Groups 3D elements that take input. | `Children` |
| `ModelUIElement3D` | class | Is a model that raises mouse events. | `Model` |
| `Viewport2DVisual3D` | class | Puts a live 2D element on a 3D shape. | `Geometry`, `Material`, `Visual`, `SetIsVisualHostMaterial`, `CacheMode` (stores the 2D picture for reuse, default `null`), `IsVisualHostMaterialProperty` (identifier of the attached property that marks the material) |
| `Viewport3DVisual` | class | Shows a 3D scene as a 2D visual, without a control. | `Camera`, `Viewport`, `Children` |

<details>
<summary><code>ModelVisual3D</code>, <code>ModelUIElement3D</code> and <code>Visual3DCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ModelVisual3D.Content` | property | `Model3D?` | The model this item shows. The default is `null`. |
| `ModelUIElement3D.Model` | property | `Model3D?` | The model that takes input. The default is `null`. |
| `Add`, `Insert` | method | `void Add(Visual3D value)`<br>`void Insert(int index, Visual3D value)` | Add a child. `Insert` throws `ArgumentOutOfRangeException` for a bad index. Through `IList`, a wrong type throws `ArgumentException`. `Add` and `Insert` throw `InvalidOperationException` for a child that has a parent or would form a loop. |

</details>

<details>
<summary><code>Visual3D</code> members</summary>

Calls from another thread throw `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Transform` | property | `Transform3D` | Moves, resizes or turns the item. Default `Transform3D.Identity`. |
| `BeginAnimation`, `ApplyAnimationClock` | method | `void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation)`<br>`void BeginAnimation(DependencyProperty dp, AnimationTimeline? animation, HandoffBehavior handoffBehavior)`<br>`void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock)`<br>`void ApplyAnimationClock(DependencyProperty dp, AnimationClock? clock, HandoffBehavior handoffBehavior)` | Animate a property. The default handoff is `SnapshotAndReplace`. |
| `HasAnimatedProperties` | property | `bool` (read-only) | Says if any property is animated. |
| `GetAnimationBaseValue` | method | `object? GetAnimationBaseValue(DependencyProperty dp)` | The value without animation. Throws `ArgumentNullException` for `null`. |
| `TransformToAncestor`, `TransformToDescendant` | method | `GeneralTransform3D TransformToAncestor(Visual3D ancestor)`<br>`GeneralTransform3DTo2D? TransformToAncestor(Visual ancestor)`<br>`GeneralTransform3D? TransformToDescendant(Visual3D descendant)` | Map points to a parent or child. Throw `ArgumentNullException` for `null` and `InvalidOperationException` when the two are not related. |
| `IsAncestorOf`, `IsDescendantOf` | method | `bool IsAncestorOf(DependencyObject descendant)`<br>`bool IsDescendantOf(DependencyObject ancestor)` | Test the tree. `null` throws `ArgumentNullException`. A non-visual throws `InvalidOperationException` or `ArgumentException`. |
| `FindCommonVisualAncestor` | method | `DependencyObject? FindCommonVisualAncestor(DependencyObject otherVisual)` | The nearest shared parent. Throws `ArgumentNullException` for `null`. On a 2D `Visual`, `FindCommonVisualAncestor` throws `ArgumentException` when the argument is not a visual. |
| `Visual3DChildrenCount`, `GetVisual3DChild` | protected property, protected method | `Visual3DChildrenCount`: `int` (read-only)<br>`Visual3D GetVisual3DChild(int index)` | Report the children. The base has none, so `GetVisual3DChild` throws `ArgumentOutOfRangeException`. |
| `AddVisual3DChild`, `RemoveVisual3DChild` | protected method | `void AddVisual3DChild(Visual3D child)`<br>`void RemoveVisual3DChild(Visual3D child)` | Link or unlink a child. Throw `ArgumentNullException`, or `InvalidOperationException` for a child with another parent. |
| `Visual3DModel` | protected property | `Model3D?` | The model this item draws. |
| `EvaluateEffectiveValue`, `HasEffectiveValueModifier` | protected method | `object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue)`<br>`bool HasEffectiveValueModifier(DependencyProperty dependencyProperty)` | Let the property system apply animation to a value. |

</details>

<details>
<summary><code>Viewport3DVisual</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Camera` | property | `Camera?` | The viewpoint. Default a `PerspectiveCamera`. |
| `Viewport` | property | `Rect` | The 2D rectangle that shows the scene. Default `Rect.Empty`. |
| `Children` | property | `Visual3DCollection` (read-only) | The 3D items. |
| `Parent` | property | `DependencyObject?` (read-only) | The object that holds it. |
| `Transform`, `Offset`, `Clip` | property | `Transform`: `Transform`<br>`Offset`: `Vector`<br>`Clip`: `Geometry` | Move, turn or clip the picture. |
| `Opacity`, `OpacityMask` | property | `Opacity`: `double`<br>`OpacityMask`: `Brush` | See-through settings. Opacity defaults to 1. |
| `BitmapEffect`, `BitmapEffectInput` | property | `BitmapEffect`: `BitmapEffect`<br>`BitmapEffectInput`: `BitmapEffectInput` | Limit: obsolete. They change nothing. |
| `ContentBounds`, `DescendantBounds` | property | `Rect` (read-only) | The 2D area covered. |
| `HitTest` | method | `HitTestResult? HitTest(Point point)`<br>`void HitTest(HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback, HitTestParameters hitTestParameters)` | Finds what is under a point. A geometry test throws `NotSupportedException`. `HitTest` throws `InvalidOperationException` while RPF is computing bounds. `HitTest` throws `ArgumentOutOfRangeException` when your filter callback returns an unknown value for a 3D item. |
| `HitTestCore` | protected method | `GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)` | Throws `NotSupportedException` for geometry. |
| `RenderDrawing` | method | `void RenderDrawing(DrawingContext context)` | Draws the scene. Throws `ArgumentNullException` for `null`. |

</details>

> [!IMPORTANT]
> **Limit: area hit testing.** `Viewport3DVisual` accepts point hit tests only. A geometry hit test throws `NotSupportedException`.

## Models, meshes and lights

A model is something in a scene that you can place. A mesh is a surface made of triangles.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Model3D` | abstract class | Is the base for models and lights. | `Transform`, `Bounds` |
| `Model3DGroup` | class | Groups models. | `Children` |
| `Model3DCollection` | class | Holds models. | `Add`, indexer |
| `GeometryModel3D` | class | Joins a shape with materials. | `Geometry`, `Material`, `BackMaterial` |
| `Geometry3D` | abstract class | Is the base for 3D shapes. | `Bounds` |
| `MeshGeometry3D` | class | Is a shape built from triangles. | `Positions`, `TriangleIndices`, `Normals`, `TextureCoordinates` |
| `Light` | abstract class | Is the base for lights. | `Color` |
| `AmbientLight` | class | Lights everything evenly. | `Color` |
| `DirectionalLight` | class | Sends parallel light, like the sun. | `Direction` |
| `PointLightBase` | abstract class | Is the base for lights at a position. | `Position`, `Range`, `ConstantAttenuation`, `LinearAttenuation`, `QuadraticAttenuation` |
| `PointLight` | class | Shines from one point, like a bulb. | `Position`, `Range` |
| `SpotLight` | class | Shines a cone of light. | `Direction`, `InnerConeAngle`, `OuterConeAngle` |

<details>
<summary><code>Model3D</code>, <code>GeometryModel3D</code> and group members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Model3D.Bounds` | property | `Rect3D` (read-only) | The box around the model. Throws `InvalidOperationException` when a model group contains itself. |
| `GeometryModel3D.BackMaterial` | property | `Material` | The look of the back of each triangle. The default is `null`. |
| `Model3DGroup.Children` | property | `Model3DCollection` | The models in the group. The default is an empty collection that you can add to. |
| `Add`, `Insert` | method | `void Add(Model3D item)`<br>`void Insert(int index, Model3D item)` | Members of `Model3DCollection`. `Insert` throws `ArgumentOutOfRangeException` for a bad index. Through `IList`, a wrong type throws `ArgumentException`. |

</details>

<details>
<summary><code>MeshGeometry3D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Positions` | property | `Point3DCollection` | The corners of the triangles. The default is an empty collection that you can add to. |
| `TriangleIndices` | property | `Int32Collection` | Which corners make each triangle. The default is an empty collection that you can add to. |
| `Normals` | property | `Vector3DCollection` | The direction each corner faces. The default is an empty collection that you can add to. |
| `TextureCoordinates` | property | `PointCollection` | Where each corner sits on the picture. The default is an empty collection that you can add to. |

</details>

<details>
<summary>Light members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Light.Color` | property | `Color` | The color of the light. The default is white. |
| `DirectionalLight.Direction` | property | `Vector3D` | Which way the light travels. The default is `(0, 0, -1)`. |
| `PointLightBase.Position` | property | `Point3D` | Where the light is. The default is `(0, 0, 0)`. |
| `PointLightBase.Range` | property | `double` | How far the light reaches. The default is positive infinity (no limit). |
| `PointLightBase.ConstantAttenuation` | property | `double` | Fading that does not change with distance. The default is `1`. |
| `PointLightBase.LinearAttenuation` | property | `double` | Fading that grows with distance. The default is `0`. |
| `PointLightBase.QuadraticAttenuation` | property | `double` | Fading that grows with distance squared. The default is `0`. |
| `SpotLight.Direction` | property | `Vector3D` | Which way the cone points. The default is `(0, 0, -1)`. |
| `SpotLight.OuterConeAngle` | property | `double` | The angle of the whole cone, in degrees. The default is `90`. |
| `SpotLight.InnerConeAngle` | property | `double` | The angle of the fully lit part. The default is `180`. |

</details>

Attenuation means how fast light fades with distance.

## Materials

A material says how a surface looks.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Material` | abstract class | Is the base for materials. | None of its own |
| `DiffuseMaterial` | class | Is a matte surface. | `Brush`, `Color`, `AmbientColor` |
| `SpecularMaterial` | class | Adds a shiny highlight. | `Brush`, `Color`, `SpecularPower` |
| `EmissiveMaterial` | class | Makes a surface glow. | `Brush`, `Color` |
| `MaterialGroup` | class | Layers several materials. | `Children` |
| `MaterialCollection` | class | Holds materials. | `Add`, indexer |

<details>
<summary>Material members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DiffuseMaterial.Brush` | property | `Brush` | Paints the surface. The default is `null`. |
| `SpecularMaterial.Brush` | property | `Brush` | Paints the highlight. The default is `null`. |
| `EmissiveMaterial.Brush` | property | `Brush` | Paints the glow. The default is `null`. |
| `DiffuseMaterial.Color` | property | `Color` | Tints the surface. The default is white. |
| `DiffuseMaterial.AmbientColor` | property | `Color` | Tints the ambient light on the surface. The default is white. |
| `SpecularMaterial.Color` | property | `Color` | Tints the highlight. The default is white. |
| `SpecularMaterial.SpecularPower` | property | `double` | Higher values make a smaller highlight. The default is `40`. |
| `EmissiveMaterial.Color` | property | `Color` | Tints the glow. The default is white. |
| `MaterialGroup.Children` | property | `MaterialCollection` | The layers. The default is an empty collection that you can add to. |
| `Add`, `Insert` | method | `void Add(Material item)`<br>`void Insert(int index, Material item)` | Members of `MaterialCollection`. `Insert` throws `ArgumentOutOfRangeException` for a bad index. Through `IList`, a wrong type throws `ArgumentException`. |

</details>

> [!IMPORTANT]
> **Limit: no see-through materials.** A transparent material layer, a gradient brush or a picture brush throws `NotSupportedException` when RPF draws the scene.

## Cameras

A camera is the point you look from.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Camera` | abstract class | Is the base for cameras. | `Transform` |
| `ProjectionCamera` | abstract class | Is the base for cameras with a position. | `Position`, `LookDirection`, `UpDirection`, `NearPlaneDistance`, `FarPlaneDistance` |
| `PerspectiveCamera` | class | Makes far things look smaller. | `FieldOfView` |
| `OrthographicCamera` | class | Keeps far things the same size. | `Width` |
| `MatrixCamera` | class | Uses matrices you supply. | `ViewMatrix`, `ProjectionMatrix` |

<details>
<summary>Camera members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `ProjectionCamera.Position` | property | `Point3D` | Where the camera is. The default is `(0, 0, 0)`. |
| `ProjectionCamera.LookDirection` | property | `Vector3D` | Which way it looks. The default is `(0, 0, -1)`. |
| `ProjectionCamera.UpDirection` | property | `Vector3D` | Which way is up. The default is `(0, 1, 0)`. |
| `ProjectionCamera.NearPlaneDistance` | property | `double` | Nearer things are not drawn. The default is `0.125`. |
| `ProjectionCamera.FarPlaneDistance` | property | `double` | Farther things are not drawn. The default is positive infinity (no limit). |
| `PerspectiveCamera.FieldOfView` | property | `double` | The view width in degrees. The default is `45`. |
| `OrthographicCamera.Width` | property | `double` | The width of the view box. The default is `2`. |
| `MatrixCamera.ViewMatrix` | property | `Matrix3D` | Places the camera. The default is the identity matrix. |
| `MatrixCamera.ProjectionMatrix` | property | `Matrix3D` | Flattens the scene. The default is the identity matrix. |

</details>

## Moving and rotating

A transform moves, resizes or turns things.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Transform3D` | abstract class | Is the base for 3D transforms. | `Value`, `Identity`, `Transform`, `IsAffine` |
| `AffineTransform3D` | abstract class | Is the base for transforms that keep straight lines straight and parallel. | None of its own |
| `TranslateTransform3D` | class | Moves. | `OffsetX`, `OffsetY`, `OffsetZ` |
| `ScaleTransform3D` | class | Resizes. | `ScaleX`, `ScaleY`, `ScaleZ`, `CenterX` |
| `RotateTransform3D` | class | Turns around a point. | `Rotation`, `CenterX`, `CenterY`, `CenterZ` |
| `MatrixTransform3D` | class | Applies your own matrix. | `Matrix` |
| `Transform3DGroup` | class | Applies several in order. | `Children` |
| `Transform3DCollection` | class | Holds transforms. | `Add`, indexer |
| `Rotation3D` | abstract class | Is the base for rotations. | `Identity` |
| `AxisAngleRotation3D` | class | Turns by an angle around a line. | `Axis`, `Angle` |
| `QuaternionRotation3D` | class | Turns using a quaternion. | `Quaternion` |

<details>
<summary>Transform and rotation members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `TranslateTransform3D.OffsetX` | property | `double` | Move along X. The default is `0`. |
| `TranslateTransform3D.OffsetY` | property | `double` | Move along Y. The default is `0`. |
| `TranslateTransform3D.OffsetZ` | property | `double` | Move along Z. The default is `0`. |
| `ScaleTransform3D.ScaleX` | property | `double` | Width factor. The default is `1`. |
| `ScaleTransform3D.ScaleY` | property | `double` | Height factor. The default is `1`. |
| `ScaleTransform3D.ScaleZ` | property | `double` | Depth factor. The default is `1`. |
| `ScaleTransform3D.CenterX` | property | `double` | X of the fixed point. The default is `0`. |
| `ScaleTransform3D.CenterY` | property | `double` | Y of the fixed point. The default is `0`. |
| `ScaleTransform3D.CenterZ` | property | `double` | Z of the fixed point. The default is `0`. |
| `RotateTransform3D.Rotation` | property | `Rotation3D` | The turn to apply. The default is `Rotation3D.Identity` (no turn). |
| `RotateTransform3D.CenterX` | property | `double` | X of the turning point. The default is `0`. |
| `RotateTransform3D.CenterY` | property | `double` | Y of the turning point. The default is `0`. |
| `RotateTransform3D.CenterZ` | property | `double` | Z of the turning point. The default is `0`. |
| `MatrixTransform3D.Matrix` | property | `Matrix3D` | The matrix to apply. The default is the identity matrix. |
| `Transform3DGroup.Children` | property | `Transform3DCollection` | The transforms. The default is an empty collection that you can add to. |
| `AxisAngleRotation3D.Axis` | property | `Vector3D` | The line to turn around. The default is `(0, 1, 0)`. |
| `AxisAngleRotation3D.Angle` | property | `double` | The turn in degrees. The default is `0`. |
| `Add`, `Insert` | method | `void Add(Transform3D item)`<br>`void Insert(int index, Transform3D item)` | Members of `Transform3DCollection`. `Insert` throws `ArgumentOutOfRangeException` for a bad index. Through `IList`, a wrong type throws `ArgumentException`. |

</details>

> [!IMPORTANT]
> **Limit: transforms that collapse a shape.** RPF draws only finite transforms that can be reversed. A scale of zero throws `NotSupportedException`.

## Mapping between spaces

These map positions between 3D and 2D. Use them to find where a point lands.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `GeneralTransform3D` | abstract class | Maps 3D points to other 3D points. | `Transform`, `TryTransform`, `TransformBounds`, `Inverse` |
| `GeneralTransform3DGroup` | class | Applies several in order. | `Children` |
| `GeneralTransform3DCollection` | class | Holds those transforms. | `Add`, indexer |
| `GeneralTransform3DTo2D` | class | Maps a 3D point to the screen. | `Transform`, `TransformBounds`, `TryTransform` |
| `GeneralTransform2DTo3D` | class | Maps a 2D point onto a 3D surface. | `Transform`, `TryTransform` |

The `Transform` method of `GeneralTransform3D`, `GeneralTransform3DTo2D` and `GeneralTransform2DTo3D` throws `InvalidOperationException` when the point cannot be transformed. `TryTransform` returns `false` instead.

<details>
<summary><code>GeneralTransform3DCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GeneralTransform3DCollection` | constructor | `new GeneralTransform3DCollection(IEnumerable<GeneralTransform3D> collection)` | Copies the items. Throws `ArgumentException` for a `null` item. |
| `Add`, `Insert` | method | `void Add(GeneralTransform3D value)`<br>`void Insert(int index, GeneralTransform3D value)` | `Add` and `Insert` throw `ArgumentException` for a `null` value, and through `IList` for a wrong type. |
| `CopyTo` | method | `void CopyTo(GeneralTransform3D[] array, int index)` | `CopyTo` throws `ArgumentOutOfRangeException` when the index is negative or the array is too small. Through `ICollection`, `CopyTo` throws `ArgumentException` for a wrong array type or rank. |

</details>

## Hit testing

[Hit testing](../graphics/drawings-and-visuals.md) in 3D uses a ray, a line that starts at one point and goes one way. See [3D graphics](../graphics/3d.md#find-what-the-user-clicked).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `HitTestParameters3D` | abstract class | Is the base for 3D hit test input. | None of its own |
| `RayHitTestParameters` | class | Hit tests with a ray. | `Origin`, `Direction` |
| `RayHitTestResult` | abstract class | Describes what a ray hit. | `PointHit`, `VisualHit`, `ModelHit`, `DistanceToRayOrigin` |
| `RayMeshGeometry3DHitTestResult` | class | Adds which triangle a ray hit. | `MeshHit`, `VertexIndex1`, `VertexWeight1`, `VertexIndex2`, `VertexIndex3`, `VertexWeight2`, `VertexWeight3` (the other corners of the triangle) |

## Math types

A point is a position. A vector is a direction and a length. A matrix is a grid of numbers that stores a transform. A quaternion is four numbers that describe a rotation.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Point3D` | struct | Holds a 3D position. | `X`, `Y`, `Z`, `Offset`, `Parse` |
| `Vector3D` | struct | Holds a 3D direction and length. | `Length`, `Normalize`, `DotProduct`, `CrossProduct`, `AngleBetween` |
| `Point4D` | struct | Holds four values, used in matrix math. | `X`, `Y`, `Z`, `W` |
| `Size3D` | struct | Holds width, height and depth. | `X`, `Y`, `Z`, `Empty` |
| `Rect3D` | struct | Holds a box in 3D. | `Location`, `Size`, `Contains`, `Union`, `Intersect` |
| `Matrix3D` | struct | Holds a 4 by 4 transform. | `Identity`, `Translate`, `Scale`, `Rotate`, `Invert`, `Transform` |
| `Quaternion` | struct | Holds a rotation. | `Axis`, `Angle`, `Slerp`, `Normalize` |
| `Point3DCollection` | class | Holds positions, such as mesh corners. | `Add`, `Parse`, indexer |
| `Vector3DCollection` | class | Holds directions, such as surface normals. | `Add`, `Parse`, indexer |

<details>
<summary><code>Point3DCollection</code> and <code>Vector3DCollection</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Point3DCollection`, `Vector3DCollection` | constructor | `(int capacity)` and other forms | The `Point3DCollection` and `Vector3DCollection` constructors throw `ArgumentOutOfRangeException` for a negative capacity. |
| `Add`, `Insert` | method | `void Add(Point3D item)`<br>`void Insert(int index, Point3D item)`<br>`void Add(Vector3D item)`<br>`void Insert(int index, Vector3D item)` | Add an item. `Insert` throws `ArgumentOutOfRangeException` for a bad index. Through `IList`, a wrong type throws `ArgumentException`. |

</details>

<details>
<summary><code>Point3D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X`, `Y`, `Z` | property | `double` | The position. Default 0. |
| `Offset` | method | `void Offset(double x, double y, double z)` | Moves this point. |
| `Add`, `Subtract` | method | `static Point3D Add(Point3D point, Vector3D vector)`<br>`static Vector3D Subtract(Point3D a, Point3D b)`<br>`static Point3D Subtract(Point3D point, Vector3D vector)` | Add a vector, or subtract a vector or point. Point minus point gives a `Vector3D`. |
| `Multiply` | method | `static Point3D Multiply(Point3D value, Matrix3D matrix)` | Applies a matrix. |
| `Equals`, `Parse`, `ToString` | method | `bool Equals(Point3D other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Point3D a, Point3D b)`<br>`static Point3D Parse(string source)`<br>`string ToString()`<br>`string ToString(IFormatProvider? provider)` | Compare, read and write text. `Parse` throws `FormatException` for bad text. |

</details>

<details>
<summary><code>Vector3D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X`, `Y`, `Z` | property | `double` | The direction and length. Default 0. |
| `Length`, `LengthSquared` | property | `double` (read-only) | The length, or its square, which is cheaper. |
| `Normalize` | method | `void Normalize()` | Sets the length to 1. |
| `Negate` | method | `void Negate()` | Reverses the direction. |
| `Add`, `Subtract` | method | `static Point3D Add(Vector3D a, Point3D b)`<br>`static Vector3D Add(Vector3D a, Vector3D b)`<br>`static Point3D Subtract(Vector3D a, Point3D b)`<br>`static Vector3D Subtract(Vector3D a, Vector3D b)` | Combine with a vector or point. |
| `Multiply`, `Divide` | method | `static Vector3D Multiply(Vector3D value, Matrix3D matrix)`<br>`static Vector3D Multiply(Vector3D value, double scalar)`<br>`static Vector3D Multiply(double scalar, Vector3D value)`<br>`static Vector3D Divide(Vector3D value, double scalar)` | Scale by a number, or apply a matrix. |
| `DotProduct`, `CrossProduct`, `AngleBetween` | method | `static double DotProduct(Vector3D a, Vector3D b)`<br>`static Vector3D CrossProduct(Vector3D a, Vector3D b)`<br>`static double AngleBetween(Vector3D a, Vector3D b)` | Vector math. The angle is in degrees. |
| `Equals`, `Parse`, `ToString` | method | `bool Equals(Vector3D other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Vector3D a, Vector3D b)`<br>`static Vector3D Parse(string source)`<br>`string ToString()`<br>`string ToString(IFormatProvider? provider)` | Compare, read and write text. `Parse` throws `FormatException` for bad text. |

</details>

<details>
<summary><code>Point4D</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X`, `Y`, `Z`, `W` | property | `double` | The four numbers. Default 0. |
| `Offset` | method | `void Offset(double x, double y, double z, double w)` | Adds to each number. |
| `Add`, `Subtract` | method | `static Point4D Add(Point4D a, Point4D b)`<br>`static Point4D Subtract(Point4D a, Point4D b)` | Combine two points. |
| `Multiply` | method | `static Point4D Multiply(Point4D value, Matrix3D matrix)` | Applies a matrix. |
| `Equals`, `Parse`, `ToString` | method | `bool Equals(Point4D other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Point4D a, Point4D b)`<br>`static Point4D Parse(string source)`<br>`string ToString()`<br>`string ToString(IFormatProvider? provider)` | Compare, read and write text. `Parse` throws `FormatException` for bad text. |

</details>

<details>
<summary><code>Size3D</code> members</summary>

A negative size throws `ArgumentException`. Setting a side of `Empty` throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X`, `Y`, `Z` | property | `double` | Width, height and depth. A negative value throws `ArgumentException`. Setting one on `Empty` throws `InvalidOperationException`. |
| `Empty`, `IsEmpty` | property | `Empty`: `static Size3D` (read-only)<br>`IsEmpty`: `bool` (read-only) | The size of nothing, and a test for it. |
| `Size3D` | constructor | `Size3D(double x, double y, double z)` | Throws `ArgumentException` for a negative value. |
| `Equals`, `Parse`, `ToString` | method | `bool Equals(Size3D other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Size3D a, Size3D b)`<br>`static Size3D Parse(string source)`<br>`string ToString()`<br>`string ToString(IFormatProvider? provider)` | Compare, read and write text. `Parse` throws `FormatException` for bad text. |

</details>

<details>
<summary><code>Rect3D</code> members</summary>

Changing `Empty` throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Location`, `Size` | property | `Location`: `Point3D`<br>`Size`: `Size3D` | The corner and size of the box. Setting `Location` or `Size` on `Empty` throws `InvalidOperationException`. |
| `X`, `Y`, `Z`, `SizeX`, `SizeY`, `SizeZ` | property | `double` | The same values one at a time. Setting one on `Empty` throws `InvalidOperationException`. A negative `SizeX`, `SizeY` or `SizeZ` throws `ArgumentException`, also in the `Rect3D` constructor. |
| `Empty`, `IsEmpty` | property | `Empty`: `static Rect3D` (read-only)<br>`IsEmpty`: `bool` (read-only) | The box that holds nothing, and a test for it. |
| `Contains`, `IntersectsWith` | method | `bool Contains(Point3D point)`<br>`bool Contains(Rect3D rect)`<br>`bool Contains(double x, double y, double z)`<br>`bool IntersectsWith(Rect3D rect)` | Test a point or box for overlap. |
| `Union`, `Intersect` | method | `void Union(Point3D point)`<br>`void Union(Rect3D rect)`<br>`static Rect3D Union(Rect3D rect, Point3D point)`<br>`static Rect3D Union(Rect3D a, Rect3D b)`<br>`void Intersect(Rect3D rect)`<br>`static Rect3D Intersect(Rect3D a, Rect3D b)` | Grow to cover another, or keep the overlap. |
| `Offset` | method | `void Offset(Vector3D offset)`<br>`void Offset(double x, double y, double z)`<br>`static Rect3D Offset(Rect3D rect, Vector3D offset)`<br>`static Rect3D Offset(Rect3D rect, double x, double y, double z)` | Moves the box. `Offset` throws `InvalidOperationException` for `Empty`. |
| `Equals`, `Parse`, `ToString` | method | `bool Equals(Rect3D other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Rect3D a, Rect3D b)`<br>`static Rect3D Parse(string source)`<br>`string ToString()`<br>`string ToString(IFormatProvider? provider)` | Compare, read and write text. |

</details>

<details>
<summary><code>Matrix3D</code> members</summary>

The `Prepend` forms apply the change before the transform already there. The others apply it after. A new matrix is the identity.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `M11`, `M12`, `M13`, `M14`, `M21`, `M22`, `M23`, `M24`, `M31`, `M32`, `M33`, `M34`, `OffsetX`, `OffsetY`, `OffsetZ`, `M44` | property | `double` | The 16 numbers. `OffsetX`, `OffsetY` and `OffsetZ` move. |
| `Identity`, `SetIdentity`, `IsIdentity` | property, method | `Identity`: `static Matrix3D` (read-only)<br>`void SetIdentity()`<br>`IsIdentity`: `bool` (read-only) | The matrix that changes nothing, a reset to it and a test. |
| `IsAffine` | property | `bool` (read-only) | Says if parallel lines stay parallel. |
| `Determinant`, `HasInverse` | property | `Determinant`: `double` (read-only)<br>`HasInverse`: `bool` (read-only) | Test whether it can be undone. |
| `Invert` | method | `void Invert()` | Undoes it. Throws `InvalidOperationException` when there is no inverse. |
| `Append`, `Prepend`, `Multiply` | method | `void Append(Matrix3D matrix)`<br>`void Prepend(Matrix3D matrix)`<br>`static Matrix3D Multiply(Matrix3D a, Matrix3D b)` | Combine two matrices. |
| `Translate`, `TranslatePrepend` | method | `void Translate(Vector3D offset)`<br>`void TranslatePrepend(Vector3D offset)` | Add a move. |
| `Scale`, `ScalePrepend`, `ScaleAt`, `ScaleAtPrepend` | method | `void Scale(Vector3D scale)`<br>`void ScalePrepend(Vector3D scale)`<br>`void ScaleAt(Vector3D scale, Point3D center)`<br>`void ScaleAtPrepend(Vector3D scale, Point3D center)` | Add a resize, at the origin or a point. |
| `Rotate`, `RotatePrepend`, `RotateAt`, `RotateAtPrepend` | method | `void Rotate(Quaternion rotation)`<br>`void RotatePrepend(Quaternion rotation)`<br>`void RotateAt(Quaternion rotation, Point3D center)`<br>`void RotateAtPrepend(Quaternion rotation, Point3D center)` | Add a turn from a quaternion. |
| `Transform` | method | `Point3D Transform(Point3D point)`<br>`void Transform(Point3D[]? points)`<br>`Point4D Transform(Point4D point)`<br>`void Transform(Point4D[]? points)`<br>`Vector3D Transform(Vector3D vector)`<br>`void Transform(Vector3D[]? vectors)` | Applies the matrix to points or vectors. |
| `Equals` | method | `bool Equals(Matrix3D other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Matrix3D a, Matrix3D b)` | Compares all numbers. |
| `Parse` | method | `static Matrix3D Parse(string source)` | Reads text. `Parse` throws `FormatException` for bad text. |

</details>

<details>
<summary><code>Quaternion</code> members</summary>

A quaternion built from a zero-length axis throws `InvalidOperationException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `X`, `Y`, `Z`, `W` | property | `double` | The four numbers. A new quaternion is the identity. |
| `Axis`, `Angle` | property | `Axis`: `Vector3D` (read-only)<br>`Angle`: `double` (read-only) | The rotation as an axis and degrees. |
| `Identity`, `IsIdentity` | property | `Identity`: `static Quaternion` (read-only)<br>`IsIdentity`: `bool` (read-only) | The rotation that does nothing, and a test. |
| `IsNormalized` | property | `bool` (read-only) | Says if the length is 1. |
| `Quaternion` | constructor | `Quaternion(Vector3D axisOfRotation, double angleInDegrees)` | Throws `InvalidOperationException` for a zero-length axis. |
| `Normalize` | method | `void Normalize()` | Sets the length to 1. |
| `Conjugate` | method | `void Conjugate()` | Reverses the direction of turn. |
| `Invert` | method | `void Invert()` | Makes the opposite rotation. |
| `Add`, `Subtract`, `Multiply` | method | `static Quaternion Add(Quaternion a, Quaternion b)`<br>`static Quaternion Subtract(Quaternion a, Quaternion b)`<br>`static Quaternion Multiply(Quaternion a, Quaternion b)` | Combine quaternions. `Multiply` chains rotations. |
| `Slerp` | method | `static Quaternion Slerp(Quaternion from, Quaternion to, double t)`<br>`static Quaternion Slerp(Quaternion from, Quaternion to, double t, bool useShortestPath)` | Blends from one rotation to another. By default it takes the shortest path. |
| `Equals`, `Parse`, `ToString` | method | `bool Equals(Quaternion other)`<br>`bool Equals(object? obj)`<br>`static bool Equals(Quaternion a, Quaternion b)`<br>`static Quaternion Parse(string source)`<br>`string ToString()`<br>`string ToString(IFormatProvider? provider)` | Compare, read and write text. `Parse` throws `FormatException` for bad text. |

</details>

## Type converters and value serializers

A [type converter](../fundamentals/xaml.md) reads text and a value serializer writes it. You rarely call these.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Matrix3DConverter` | class | Reads a `Matrix3D` from text. | `ConvertFrom` |
| `Point3DConverter` | class | Reads a `Point3D`. | `ConvertFrom` |
| `Point4DConverter` | class | Reads a `Point4D`. | `ConvertFrom` |
| `Vector3DConverter` | class | Reads a `Vector3D`. | `ConvertFrom` |
| `Size3DConverter` | class | Reads a `Size3D`. | `ConvertFrom` |
| `Rect3DConverter` | class | Reads a `Rect3D`. | `ConvertFrom` |
| `QuaternionConverter` | class | Reads a `Quaternion`. | `ConvertFrom` |
| `Point3DCollectionConverter` | class | Reads a list of points. | `ConvertFrom` |
| `Vector3DCollectionConverter` | class | Reads a list of vectors. | `ConvertFrom` |

The next types are in `System.Windows.Media.Media3D.Converters`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Matrix3DValueSerializer` | class | Writes a `Matrix3D`. | `ConvertToString` |
| `Point3DValueSerializer` | class | Writes a `Point3D`. | `ConvertToString` |
| `Point4DValueSerializer` | class | Writes a `Point4D`. | `ConvertToString` |
| `Vector3DValueSerializer` | class | Writes a `Vector3D`. | `ConvertToString` |
| `Size3DValueSerializer` | class | Writes a `Size3D`. | `ConvertToString` |
| `Rect3DValueSerializer` | class | Writes a `Rect3D`. | `ConvertToString` |
| `QuaternionValueSerializer` | class | Writes a `Quaternion`. | `ConvertToString` |
| `Point3DCollectionValueSerializer` | class | Writes a list of points. | `ConvertToString` |
| `Vector3DCollectionValueSerializer` | class | Writes a list of vectors. | `ConvertToString` |

## See also

- [3D graphics](../graphics/3d.md)
- [Viewport3D](../controls/viewport-3d.md)
- [System.Windows.Media](system-windows-media.md)
