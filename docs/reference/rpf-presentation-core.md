# RPF namespaces in PresentationCore

[Docs](../README.md) > [API reference](README.md) > RPF namespaces in PresentationCore

These types are RPF's own additions to `PresentationCore`. They are not part of WPF. Most app developers need only the two setup classes in the first section.

The other types are for people who build a **host** or a renderer. A host is the code that owns a native window and feeds it input. A **renderer** is the code that draws the pixels. The [platform architecture](../platform/architecture.md) page shows how these parts fit. Code that uses these types does not run on Microsoft's WPF. [Member conventions](member-conventions.md) explains shared member patterns.

## Setup for trimmed apps

[Trimming and Native AOT](../platform/native-aot-and-trimming.md) can remove code that reflection needs, so you register that code once at startup. These two classes are in the `RPF` namespace.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DataObjectJsonResolverRegistry` | class | Tells the clipboard and drag and drop how to read and write your types as JSON. | `Register` |
| `ShaderEffectTypeRegistry` | class | Keeps the constructors of your own `ShaderEffect` classes, which copying them needs. `Register` throws `ArgumentException` for a type that is abstract or not a `ShaderEffect`. | `Register`, `ReflectionFallbackEnabled` |

Register a source-generated JSON context that covers every type you copy:

```csharp
using System.Text.Json.Serialization;
using RPF;

public sealed record Note(string Title, string Body);

[JsonSerializable(typeof(Note))]
internal sealed partial class AppJsonContext : JsonSerializerContext;

// At startup:
DataObjectJsonResolverRegistry.Register(AppJsonContext.Default);
```

For Native AOT, also call `ShaderEffectTypeRegistry.Register` for each effect class. The app switch `RPF.ShaderEffectReflectionFallbackEnabled` turns the reflection fallback on or off.

## Pen and touch input from a host

The namespace `RPF.Presentation.Input` lets a host turn raw pen and finger reports into normal RPF input. A **report** is one message from the hardware, such as "the pen moved here".

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `HostPointerProcessor` | class | Turns reports into stylus, touch, manipulation and mouse events. | `Process`, `AdvanceTime`, `Dispose` |
| `HostPointerReport` | record struct | One pen or touch report. | `PointerId`, `Device`, `Action`, `Position`, `Pressure`, `TiltX`, `TiltY`, `Timestamp`, `ContactWidth`, `ContactHeight`, `PenState` |
| `HostPointerDevice` | enum | What made the report. | Values: `Mouse`, `Pen`, `Touch` |
| `HostPointerAction` | enum | What happened. | Values: `Move`, `Down`, `Up`, `Cancel`, `ProximityIn`, `ProximityOut` |
| `HostPenState` | enum | Extra state of a pen. | Values: `None`, `Inverted`, `Barrel` |
| `IHostPointerPromotion` | interface | Receives the mouse input made from pen or touch that no handler used. | `MouseDown`, `MouseMove`, `MouseUp`, `MouseLeave`, `MouseCancel` |
| `IHostMouseHistory` | interface | Supplies the mouse positions seen between two events. | `GetIntermediatePoints` |
| `HostMouseHistory` | class | Holds that source for `Mouse.GetIntermediatePoints`. | `Provider` |
| `ManipulationClock` | class | Lets a host or a test drive manipulation timing by hand. | `SetSource`, `ReportFrame` |

<details>
<summary><code>HostPointerProcessor</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Process` | method | `(in HostPointerReport report)` → `void` | Feeds in one report. Throws `ObjectDisposedException` after `Dispose` and `InvalidOperationException` when the position is not finite. |
| `AdvanceTime` | method | `(int timestamp)` → `void` | Moves the hold gesture clock. Throws `ObjectDisposedException` after `Dispose`. |

</details>

## Platform services

A platform registers these services so that WPF features work with the operating system.

### Text input, cursors and drag and drop

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IInputMethodService` | interface | Shows the dialogs of the system's input method. | `ShowConfigureUI`, `ShowRegisterWordUI`, `CanShowConfigurationUI`, `CanShowRegisterWordUI` |
| `InputMethodServices` | class | Connects `InputMethod` to the system and reports its state. | `Register`, `ReportState` |
| `INativeCursorHandleReader` | interface | Reads the image of a native cursor. | `TryRead` |
| `NativeCursorHandles` | class | Holds that reader. | `Reader` |
| `INativeDragSource` | interface | Starts a drag with the operating system. | `TryBegin`, `Cancel` |
| `INativeDragProgress` | interface | Receives the progress of a system drag. | `GiveFeedback`, `QueryContinueDrag`, `EffectChanged` (the drop would now do something else), `Completed`, `Cancelled` |
| `NativeDragDropHost` | class | Lets drags that start in a window leave the app. | `Register`, `Unregister` |
| `NativeDropTarget` | class | Raises drag events for a drag that comes from another app. | `DragEnter`, `DragOver`, `DragLeave`, `Drop`, `Retire` (stops using this target) |
| `DataObjectSerialization` | class | Turns objects into the bytes that the clipboard and drag and drop carry. | `TryEncode`, `TryDecode`, `Encode`, `IsUnsupported` |

### Native windows for HwndSource

`HwndSource` creates windows through these types. Without a factory, it uses a pretend handle and shows no window.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `HwndSourceRuntime` | class | Holds the window factory and runs window messages. | `WindowFactory`, `PumpWindows` |
| `IHwndSourceWindowFactory` | interface | Creates native windows. | `Create` |
| `IHwndSourceWindow` | interface | One native window. | `Handle`, `Resize`, `Invalidate`, `Pump`, `SupportsWindowMessages`, `ClientWidth`, `ClientHeight`, `DpiScaleX`, `DpiScaleY`, `SetBackgroundColor`, `SetSoftwareOnly` |
| `IHwndSourceWindowClient` | interface | Receives what happens to the window. | `RootVisual`, `OnClientSizeChanged`, `OnDpiChanged`, `OnWindowMessage` |

<details>
<summary>An <code>HwndSource</code> override that throws</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `HwndSource.OnMnemonicCore` | protected method | `(ref MSG msg, ModifierKeys modifiers)` → `bool` | Offers an access key to the window. Throws `ArgumentException` for a message that is not a key message. |

</details>

### Web settings

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IInternetSettingsProvider` | interface | Supplies the system's user agent, cookies and security zones to web requests. | `UserAgent`, `GetCookie`, `SetCookie`, `MapUrlToZone` |
| `InternetSettings` | class | Holds that provider. | `Provider` |

A user agent is the text that names your app to a web server. With no provider, RPF uses its own and keeps cookies in memory.

## Drawing capture for renderers

A renderer can record drawing calls and draw them later. A **draw command** is one recorded step, such as "draw this image". Your app code normally uses `OnRender` and `DrawingContext` instead. See [Drawings and visuals](../graphics/drawings-and-visuals.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `DrawingRecorder` | class | A `DrawingContext` that stores each call as a command. | `Commands`, `Reset`, `Dispose` |
| `DrawingContextExtensions` | class | Adds short drawing methods to any `DrawingContext`. | `DrawText`, `DrawVisual`, `PushClip` |
| `DrawingCommandBounds` | class | Measures the area that recorded commands cover. | `Measure`, `MeasureOpacityMask` |
| `ImageDrawingCommandExtensions` | class | Reads the current rectangle of a recorded image. | `GetCurrentRectangle` |
| `DrawingResourceDrawCommand` | record | A recorded `Drawing`. | `Drawing` |
| `TransformDrawCommand` | record | Moves, turns or scales the commands inside it. | `Transform`, `Guidelines` |
| `OpacityDrawCommand` | record | Makes the commands inside it see-through. | `Opacity`, `OpacityClock`, `GetOpacity` |
| `OpacityMaskDrawCommand` | record | Fades the commands inside it with a brush. | `OpacityMask` |
| `EffectDrawCommand` | record | Keeps an old bitmap effect scope. It does not change any pixels. | `Effect`, `EffectInput` |
| `ShaderEffectExecutor` | class | Runs the pixel shader of a `ShaderEffect` over drawn pixels. | `TryCreate`, `Execute`, `GetSamplerBrush`, `GetRenderBounds`, `SamplerCount` (how many inputs), `IsSamplerUsed`, `IsImplicitInput` (the input is the element's own pixels) |
| `FrozenBrushes` | class | Creates read-only brushes. | `Create` |

<details>
<summary>Drawing capture and serialization members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `DrawingRecorder.Reset` | method | `()` → `void` | Clears the commands. Throws `InvalidOperationException` when the recorder publishes a drawing, such as the one `DrawingVisual.RenderOpen` returns. |
| `DrawingCommandBounds.Measure` | static method | `(IReadOnlyList<DrawCommand> commands, int start, int count)` → `Rect` | Measures a range. Throws `ArgumentOutOfRangeException` when the range is outside the list. |
| `DrawingCommandBounds.MeasureOpacityMask` | static method | `(Visual visual)` → `Rect` | Measures the area an opacity mask covers. `MeasureOpacityMask` throws `InvalidOperationException` when a visual's bounds depend on itself, and `NotSupportedException` past 128 nested visuals. |
| `DataObjectSerialization.TryEncode` | static method | `(IDataObject data, string format, out byte[] bytes)` → `bool` | Serializes one format. Throws `ArgumentException` for an empty format name. |
| `DataObjectSerialization.IsUnsupported` | static method | `(IDataObject data, string format)` → `bool` | Whether the object cannot be written. Throws `ArgumentException` for an empty format name. |
| `DataObjectSerialization.Encode` | static method | `(IDataObject data, string format)` → `byte[]` | Serializes one format. Throws `ArgumentException` for an empty format name, `InvalidOperationException` for plain or missing data, and `NotSupportedException` for an object it cannot write. |

</details>

## Images

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `RgbaBitmapSource` | class | A read-only image made from RGBA pixel bytes, at 96 DPI. The `RgbaBitmapSource` constructor throws `ArgumentOutOfRangeException` for a size of zero or less, and `ArgumentException` when the byte count is wrong. `CopyPixels` throws `ArgumentException` for a destination that is too small. | `PixelWidth`, `PixelHeight`, `RowBytes`, `ByteLength` (bytes in the image), `CopyPixels` |
| `IBgraBitmapPixels` | interface | Gives a renderer pixels in blue, green, red, alpha order. | `HasBgra32Pixels`, `CopyBgra32Pixels` |
| `BitmapSourceHost` | class | Creates image snapshots for custom image decoders. | `CreateEncoded`, `CreateEncodedOnly`, `CreateEncodedSnapshot` |

## Hooks for visuals

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IFocusVisualProvider` | interface | Draws an extra focus outline in the last drawing pass. | `CreateFocusVisual` |
| `IVisualLayoutClipProvider` | interface | Gives renderers and hit tests the layout clip of a visual. | `LayoutClip`, `GetSupplementalLayoutClip` |
| `IVisualNavigateUriProvider` | interface | Tells a serializer where the links in a visual point. | `GetNavigateUri` |
| `DpiEventFactory` | class | Creates DPI change event data for a host. | `Create` |

## 3D viewport backends

A **viewport backend** draws a `Viewport3D` with a graphics library. These types pass a finished copy of the 3D scene to it. App code uses [3D](../graphics/3d.md) instead.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `ViewportServices` | class | Holds the chosen 3D backend. | `Provider`, `CompareExchangeProvider` |
| `IViewportFrameProvider` | interface | Renders one scene to an image. | `AcquireFrame` |
| `IViewportFrameLease` | interface | A rendered image that you keep until you dispose it. | `PixelAddress`, `PixelWidth`, `PixelHeight`, `RowBytes`, `ByteLength`, `Sequence` (frame number), `CacheIdentity` (same value means same pixels), `Retain` |
| `ViewportRendering` | class | Frees native targets that are no longer needed. | `RetireTarget` |
| `ViewportSceneSource` | class | Builds scene snapshots on the UI thread. `Prepare` throws `ArgumentOutOfRangeException` for a scale that is not finite and positive. It throws `InvalidOperationException` for a model that contains itself or a camera with no view, and `NotSupportedException` for a transform or camera it cannot use. | `Prepare`, `NotifyFrameAvailable`, `TargetRetired` |
| `TargetRetiredEventArgs` | class | Says which native target was freed. | `SourceId`, `TargetRevision` |
| `ViewportSceneSnapshot` | class | One unchanging copy of the scene. | `Instances`, `Lights`, `Materials`, `Meshes`, `View`, `Projection`, `SceneRevision`, `CameraRevision` |
| `ViewportInstance` | record struct | One placed copy of a mesh. | `Id`, `MeshId`, `World`, `FrontMaterialId`, `BackMaterialId` |
| `ViewportMeshResource` | class | The points and triangles of a shape. | `Id`, `Vertices`, `Indices`, `Revision`, `NormalMode` |
| `ViewportVertex` | record struct | One corner point of a mesh. | `X`, `Y`, `Z`, `NormalX`, `NormalY`, `NormalZ`, `U`, `V` |
| `ViewportMaterialResource` | class | The surface look, made of layers. | `Id`, `Layers`, `Revision` |
| `ViewportMaterialLayer` | record struct | One layer of a material. | `Kind`, `Color`, `Brush`, `Texture`, `SpecularPower`, `Ambient` (the color under ambient light), `TextureId` |
| `ViewportTextureResource` | class | An image that a material layer uses. | `Id`, `Pixels`, `PixelWidth`, `PixelHeight` |
| `ViewportLight` | record struct | One light. | `Kind`, `Color`, `Position`, `Direction`, `Range`, `ConstantAttenuation`, `LinearAttenuation`, `QuadraticAttenuation` (how light fades with distance), `InnerConeAngle`, `OuterConeAngle` (spot light cone) |
| `ViewportColor` | record struct | A color with alpha. | `R`, `G`, `B`, `A` |

## Accessibility bridges

An **accessibility bridge** sends the app's controls to a screen reader. An **automation peer** is the object that describes one control to it. These types are in `RPF.Presentation.Automation`. See [Accessibility](../platform/accessibility.md).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IAutomationPeerObserver` | interface | Hears about changes to automation peers, on the UI thread. | `EventRaised`, `PropertyChanged`, `PeerInvalidated`, `RootsChanged`, `NotificationRaised` |
| `AutomationPeerObservers` | class | Registers observers. | `Register`, `HasObservers` |
| `AutomationPeerTree` | class | Reads the tree of peers without changing it. | `GetChildren` |
| `AutomationPeerInvalidation` | enum | How much of the tree may have changed. | Values: `Data`, `Children`, `Subtree` |
| `IAutomationTextCaretProvider` | interface | Gives a bridge the text, caret and selection of a text field. | `Text`, `CaretOffset`, `SelectionStart`, `SelectionLength`, `SetSelection`, `SetCaretOffset` |
