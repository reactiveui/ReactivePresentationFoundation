# System.Windows.Media observables

[Docs](../README.md) > [API reference](README.md) > System.Windows.Media observables

These extension classes add `ObserveX()` members to brushes, geometry, transforms, images, effects and 3D objects. The namespaces are `System.Windows.Media`, `.Effects`, `.Imaging` and `.Media3D`.

[Graphics](../graphics/README.md) teaches the types. [RPF.Reactive](rpf-reactive.md) explains the method names, the values you receive, when to dispose and how to read the tables.

`Changed` is declared on [`Freezable`](rpf-reactive-windows-and-input.md#elements-windows-and-the-application), the base type of most objects on this page.

## Frozen objects

Many ready-made objects are [frozen](../fundamentals/dependency-properties.md#freeze-an-object), such as `Brushes.Red`.

> [!WARNING]
> **Watch out: observing a frozen object.** On the portable backend, `Brushes.Red.ObserveColor()` throws `InvalidOperationException`. `ObserveChanged()` throws on both backends. Observe your own unfrozen object instead.

A frozen object cannot change, so read its property directly. Dispose an `ObserveChanged()` subscription before you freeze the object. Removing the handler from a frozen object throws.

## Brushes and pens

See [Brushes](../graphics/brushes.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media;

var fill = new SolidColorBrush(Colors.Blue);
fill.ObserveColor()
    .Subscribe(color => status.Text = color.ToString())
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md) shows.

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `BrushObservables` | `Brush` | `ObserveOpacity`, `ObserveRelativeTransform`, `ObserveTransform` | None |
| `SolidColorBrushObservables` | `SolidColorBrush` | `ObserveColor` | None |
| `GradientBrushObservables` | `GradientBrush` | `ObserveColorInterpolationMode`, `ObserveGradientStops`, `ObserveMappingMode`, `ObserveSpreadMethod` | None |
| `GradientStopObservables` | `GradientStop` | `ObserveColor`, `ObserveOffset` | None |
| `LinearGradientBrushObservables` | `LinearGradientBrush` | `ObserveEndPoint`, `ObserveStartPoint` | None |
| `RadialGradientBrushObservables` | `RadialGradientBrush` | `ObserveCenter`, `ObserveGradientOrigin`, `ObserveRadiusX`, `ObserveRadiusY` | None |
| `TileBrushObservables` | `TileBrush` | `ObserveAlignmentX`, `ObserveAlignmentY`, `ObserveStretch`, `ObserveTileMode`, `ObserveViewbox`, `ObserveViewboxUnits`, `ObserveViewport`, `ObserveViewportUnits` | None |
| `ImageBrushObservables` | `ImageBrush` | `ObserveImageSource` | None |
| `DrawingBrushObservables` | `DrawingBrush` | `ObserveDrawing` | None |
| `VisualBrushObservables` | `VisualBrush` | `ObserveAutoLayoutContent`, `ObserveVisual` | None |
| `BitmapCacheBrushObservables` | `BitmapCacheBrush` | `ObserveAutoLayoutContent`, `ObserveBitmapCache`, `ObserveTarget` | None |
| `PenObservables` | `Pen` | `ObserveBrush`, `ObserveDashCap`, `ObserveDashStyle`, `ObserveEndLineCap`, `ObserveLineJoin`, `ObserveMiterLimit`, `ObserveStartLineCap`, `ObserveThickness` | None |
| `DashStyleObservables` | `DashStyle` | `ObserveDashes`, `ObserveOffset` | None |

## Geometry and drawings

See [Geometry](../graphics/geometry.md) and [Drawings and visuals](../graphics/drawings-and-visuals.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media;

// dot is an EllipseGeometry.
dot.ObserveRadiusX()
    .Subscribe(radius => status.Text = $"Radius {radius}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `GeometryObservables` | `Geometry` | `ObserveTransform` | None |
| `GeometryGroupObservables` | `GeometryGroup` | `ObserveChildren`, `ObserveFillRule` | None |
| `CombinedGeometryObservables` | `CombinedGeometry` | `ObserveGeometry1`, `ObserveGeometry2`, `ObserveGeometryCombineMode` | None |
| `EllipseGeometryObservables` | `EllipseGeometry` | `ObserveCenter`, `ObserveRadiusX`, `ObserveRadiusY` | None |
| `LineGeometryObservables` | `LineGeometry` | `ObserveEndPoint`, `ObserveStartPoint` | None |
| `RectangleGeometryObservables` | `RectangleGeometry` | `ObserveRadiusX`, `ObserveRadiusY`, `ObserveRect` | None |
| `PathGeometryObservables` | `PathGeometry` | `ObserveFigures`, `ObserveFillRule` | None |
| `StreamGeometryObservables` | `StreamGeometry` | `ObserveFillRule` | None |
| `PathFigureObservables` | `PathFigure` | `ObserveIsClosed`, `ObserveIsFilled`, `ObserveSegments`, `ObserveStartPoint` | None |
| `PathSegmentObservables` | `PathSegment` | `ObserveIsSmoothJoin`, `ObserveIsStroked` | None |
| `ArcSegmentObservables` | `ArcSegment` | `ObserveIsLargeArc`, `ObservePoint`, `ObserveRotationAngle`, `ObserveSize`, `ObserveSweepDirection` | None |
| `BezierSegmentObservables` | `BezierSegment` | `ObservePoint1`, `ObservePoint2`, `ObservePoint3` | None |
| `LineSegmentObservables` | `LineSegment` | `ObservePoint` | None |
| `PolyBezierSegmentObservables` | `PolyBezierSegment` | `ObservePoints` | None |
| `PolyLineSegmentObservables` | `PolyLineSegment` | `ObservePoints` | None |
| `PolyQuadraticBezierSegmentObservables` | `PolyQuadraticBezierSegment` | `ObservePoints` | None |
| `QuadraticBezierSegmentObservables` | `QuadraticBezierSegment` | `ObservePoint1`, `ObservePoint2` | None |
| `GeometryDrawingObservables` | `GeometryDrawing` | `ObserveBrush`, `ObserveGeometry`, `ObservePen` | None |
| `GlyphRunDrawingObservables` | `GlyphRunDrawing` | `ObserveForegroundBrush`, `ObserveGlyphRun` | None |
| `ImageDrawingObservables` | `ImageDrawing` | `ObserveImageSource`, `ObserveRect` | None |
| `VideoDrawingObservables` | `VideoDrawing` | `ObservePlayer`, `ObserveRect` | None |
| `DrawingGroupObservables` | `DrawingGroup` | `ObserveBitmapEffect`, `ObserveBitmapEffectInput`, `ObserveChildren`, `ObserveClipGeometry`, `ObserveGuidelineSet`, `ObserveOpacity`, `ObserveOpacityMask`, `ObserveTransform` | None |
| `DrawingImageObservables` | `DrawingImage` | `ObserveDrawing` | None |

## Transforms

See [Transforms](../graphics/transforms.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media;

// turn is a RotateTransform.
turn.ObserveAngle()
    .Subscribe(angle => status.Text = $"{angle:0} degrees")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `RotateTransformObservables` | `RotateTransform` | `ObserveAngle`, `ObserveCenterX`, `ObserveCenterY` | None |
| `ScaleTransformObservables` | `ScaleTransform` | `ObserveCenterX`, `ObserveCenterY`, `ObserveScaleX`, `ObserveScaleY` | None |
| `SkewTransformObservables` | `SkewTransform` | `ObserveAngleX`, `ObserveAngleY`, `ObserveCenterX`, `ObserveCenterY` | None |
| `TranslateTransformObservables` | `TranslateTransform` | `ObserveX`, `ObserveY` | None |
| `MatrixTransformObservables` | `MatrixTransform` | `ObserveMatrix` | None |
| `TransformGroupObservables` | `TransformGroup` | `ObserveChildren` | None |
| `GeneralTransformGroupObservables` | `GeneralTransformGroup` | `ObserveChildren` | None |

## Visuals, text, rendering and media

These cover drawing settings and media players. `CompositionTarget.ObserveRendering()` sends a value for every frame. See [Rendering](../graphics/rendering.md) and [Media playback](../graphics/media-playback.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media;

CompositionTarget.ObserveRendering()
    .Subscribe(_ => MoveBall())
    .DisposeWith(_subscriptions);
```

> [!WARNING]
> **Watch out: rendering never stops by itself.** A [static event](../reactive/observe-events.md#observe-static-events) keeps your subscription alive. Dispose it when you no longer need frames.

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `VisualObservables` | `Visual` | None | `ObserveInvalidated` |
| `CompositionTargetObservables` | `CompositionTarget` | None | Static: `ObserveRendering` |
| `RenderOptionsObservables` | `RenderOptions` | Attached: `ObserveBitmapScalingMode`, `ObserveCacheInvalidationThresholdMaximum`, `ObserveCacheInvalidationThresholdMinimum`, `ObserveCachingHint`, `ObserveClearTypeHint`, `ObserveEdgeMode` | None |
| `RenderCapabilityObservables` | `RenderCapability` | None | Static: `ObserveTierChanged` |
| `TextOptionsObservables` | `TextOptions` | Attached: `ObserveTextFormattingMode`, `ObserveTextHintingMode`, `ObserveTextRenderingMode` | None |
| `TextEffectObservables` | `TextEffect` | `ObserveClip`, `ObserveForeground`, `ObservePositionCount`, `ObservePositionStart`, `ObserveTransform` | None |
| `NumberSubstitutionObservables` | `NumberSubstitution` | Attached: `ObserveCultureOverride`, `ObserveCultureSource`, `ObserveSubstitution` | None |
| `GuidelineSetObservables` | `GuidelineSet` | `ObserveGuidelinesX`, `ObserveGuidelinesY` | None |
| `BitmapCacheObservables` | `BitmapCache` | `ObserveEnableClearType`, `ObserveRenderAtScale`, `ObserveSnapsToDevicePixels` | None |
| `MediaPlayerObservables` | `MediaPlayer` | None | `ObserveBufferingEnded`, `ObserveBufferingStarted`, `ObserveMediaEnded`, `ObserveMediaFailed`, `ObserveMediaOpened`, `ObserveScriptCommand` |
| `MediaTimelineObservables` | `MediaTimeline` | `ObserveSource` | None |

## Images

These report on bitmap images. See [Images and bitmaps](../graphics/images-and-bitmaps.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Imaging;

// photo is a BitmapImage that is still loading.
photo.ObserveDownloadCompleted()
    .Subscribe(_ => status.Text = "Downloaded")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `BitmapSourceObservables` | `BitmapSource` | None | `ObserveDecodeFailed`, `ObserveDownloadCompleted`, `ObserveDownloadFailed`, `ObserveDownloadProgress` |
| `BitmapImageObservables` | `BitmapImage` | `ObserveCacheOption`, `ObserveCreateOptions`, `ObserveDecodePixelHeight`, `ObserveDecodePixelWidth`, `ObserveRotation`, `ObserveSourceRect`, `ObserveStreamSource`, `ObserveUriCachePolicy`, `ObserveUriSource` | None |
| `BitmapDecoderObservables` | `BitmapDecoder` | None | `ObserveDownloadCompleted`, `ObserveDownloadFailed`, `ObserveDownloadProgress` |
| `CroppedBitmapObservables` | `CroppedBitmap` | `ObserveSource`, `ObserveSourceRect` | None |
| `TransformedBitmapObservables` | `TransformedBitmap` | `ObserveSource`, `ObserveTransform` | None |
| `FormatConvertedBitmapObservables` | `FormatConvertedBitmap` | `ObserveAlphaThreshold`, `ObserveDestinationFormat`, `ObserveDestinationPalette`, `ObserveSource` | None |
| `ColorConvertedBitmapObservables` | `ColorConvertedBitmap` | `ObserveDestinationColorContext`, `ObserveDestinationFormat`, `ObserveSource`, `ObserveSourceColorContext` | None |

## Effects

See [Effects](../graphics/effects.md). The `BitmapEffect` types are old and no longer draw anything. Use `BlurEffect` or `DropShadowEffect`.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Effects;

// shadow is a DropShadowEffect.
shadow.ObserveBlurRadius()
    .Subscribe(radius => status.Text = $"Blur {radius}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `BlurEffectObservables` | `BlurEffect` | `ObserveKernelType`, `ObserveRadius`, `ObserveRenderingBias` | None |
| `DropShadowEffectObservables` | `DropShadowEffect` | `ObserveBlurRadius`, `ObserveColor`, `ObserveDirection`, `ObserveOpacity`, `ObserveRenderingBias`, `ObserveShadowDepth` | None |
| `PixelShaderObservables` | `PixelShader` | `ObserveShaderRenderMode`, `ObserveUriSource` | Static: `ObserveInvalidPixelShaderEncountered` |
| `BevelBitmapEffectObservables` | `BevelBitmapEffect` | `ObserveBevelWidth`, `ObserveEdgeProfile`, `ObserveLightAngle`, `ObserveRelief`, `ObserveSmoothness` | None |
| `BitmapEffectGroupObservables` | `BitmapEffectGroup` | `ObserveChildren` | None |
| `BitmapEffectInputObservables` | `BitmapEffectInput` | `ObserveAreaToApplyEffect`, `ObserveAreaToApplyEffectUnits`, `ObserveInput` | None |
| `BlurBitmapEffectObservables` | `BlurBitmapEffect` | `ObserveKernelType`, `ObserveRadius` | None |
| `DropShadowBitmapEffectObservables` | `DropShadowBitmapEffect` | `ObserveColor`, `ObserveDirection`, `ObserveNoise`, `ObserveOpacity`, `ObserveShadowDepth`, `ObserveSoftness` | None |
| `EmbossBitmapEffectObservables` | `EmbossBitmapEffect` | `ObserveLightAngle`, `ObserveRelief` | None |
| `OuterGlowBitmapEffectObservables` | `OuterGlowBitmapEffect` | `ObserveGlowColor`, `ObserveGlowSize`, `ObserveNoise`, `ObserveOpacity` | None |

## 3D objects

These cover cameras, lights, materials, models and 3D transforms. See [3D](../graphics/3d.md).

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Media.Media3D;

// camera is a PerspectiveCamera.
camera.ObserveFieldOfView()
    .Subscribe(angle => status.Text = $"View {angle:0}")
    .DisposeWith(_subscriptions);
```

| Extension class | Extends | Property observables | Event observables |
| --- | --- | --- | --- |
| `CameraObservables` | `Camera` | `ObserveTransform` | None |
| `ProjectionCameraObservables` | `ProjectionCamera` | `ObserveFarPlaneDistance`, `ObserveLookDirection`, `ObserveNearPlaneDistance`, `ObservePosition`, `ObserveUpDirection` | None |
| `PerspectiveCameraObservables` | `PerspectiveCamera` | `ObserveFieldOfView` | None |
| `OrthographicCameraObservables` | `OrthographicCamera` | `ObserveWidth` | None |
| `MatrixCameraObservables` | `MatrixCamera` | `ObserveProjectionMatrix`, `ObserveViewMatrix` | None |
| `LightObservables` | `Light` | `ObserveColor` | None |
| `DirectionalLightObservables` | `DirectionalLight` | `ObserveDirection` | None |
| `PointLightBaseObservables` | `PointLightBase` | `ObserveConstantAttenuation`, `ObserveLinearAttenuation`, `ObservePosition`, `ObserveQuadraticAttenuation`, `ObserveRange` | None |
| `SpotLightObservables` | `SpotLight` | `ObserveDirection`, `ObserveInnerConeAngle`, `ObserveOuterConeAngle` | None |
| `DiffuseMaterialObservables` | `DiffuseMaterial` | `ObserveAmbientColor`, `ObserveBrush`, `ObserveColor` | None |
| `EmissiveMaterialObservables` | `EmissiveMaterial` | `ObserveBrush`, `ObserveColor` | None |
| `SpecularMaterialObservables` | `SpecularMaterial` | `ObserveBrush`, `ObserveColor`, `ObserveSpecularPower` | None |
| `MaterialGroupObservables` | `MaterialGroup` | `ObserveChildren` | None |
| `MeshGeometry3DObservables` | `MeshGeometry3D` | `ObserveNormals`, `ObservePositions`, `ObserveTextureCoordinates`, `ObserveTriangleIndices` | None |
| `Model3DObservables` | `Model3D` | `ObserveTransform` | None |
| `Model3DGroupObservables` | `Model3DGroup` | `ObserveChildren` | None |
| `GeometryModel3DObservables` | `GeometryModel3D` | `ObserveBackMaterial`, `ObserveGeometry`, `ObserveMaterial` | None |
| `ModelUIElement3DObservables` | `ModelUIElement3D` | `ObserveModel` | None |
| `ModelVisual3DObservables` | `ModelVisual3D` | `ObserveContent`, `ObserveTransform` | None |
| `Visual3DObservables` | `Visual3D` | `ObserveTransform` | None |
| `Viewport2DVisual3DObservables` | `Viewport2DVisual3D` | `ObserveCacheMode`, `ObserveGeometry`, `ObserveMaterial`, `ObserveVisual`<br>Attached: `ObserveIsVisualHostMaterial` | None |
| `Viewport3DVisualObservables` | `Viewport3DVisual` | `ObserveCamera`, `ObserveViewport` | None |
| `AxisAngleRotation3DObservables` | `AxisAngleRotation3D` | `ObserveAngle`, `ObserveAxis` | None |
| `QuaternionRotation3DObservables` | `QuaternionRotation3D` | `ObserveQuaternion` | None |
| `RotateTransform3DObservables` | `RotateTransform3D` | `ObserveCenterX`, `ObserveCenterY`, `ObserveCenterZ`, `ObserveRotation` | None |
| `ScaleTransform3DObservables` | `ScaleTransform3D` | `ObserveCenterX`, `ObserveCenterY`, `ObserveCenterZ`, `ObserveScaleX`, `ObserveScaleY`, `ObserveScaleZ` | None |
| `TranslateTransform3DObservables` | `TranslateTransform3D` | `ObserveOffsetX`, `ObserveOffsetY`, `ObserveOffsetZ` | None |
| `MatrixTransform3DObservables` | `MatrixTransform3D` | `ObserveMatrix` | None |
| `Transform3DGroupObservables` | `Transform3DGroup` | `ObserveChildren` | None |
| `GeneralTransform3DGroupObservables` | `GeneralTransform3DGroup` | `ObserveChildren` | None |

## See also

- [RPF.Reactive overview](rpf-reactive.md)
- [Animation observables](rpf-reactive-animation.md)
- [System.Windows.Media types](system-windows-media.md)
