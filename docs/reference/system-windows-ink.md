# System.Windows.Ink

[Docs](../README.md) > [API reference](README.md) > System.Windows.Ink

`System.Windows.Ink` holds the types for handwriting and drawing with a pen, finger or mouse. [Ink](../documents/ink.md) teaches strokes and the namespace. [InkCanvas](../controls/ink-canvas.md) is the control that collects strokes. [Member conventions](member-conventions.md) explains shared member patterns.

## Strokes and their look

A stroke is made of stylus points, which are pen samples with a position and pressure. Its drawing attributes say how it looks.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `Stroke` | class | One drawn line. | `StylusPoints`, `DrawingAttributes`, `Draw`, `HitTest`, `GetBounds`, `Clone` (more below) |
| `StrokeCollection` | class | A list of strokes that you edit, draw and save together. | `Add`, `Remove`, `HitTest`, `Erase`, `Clip`, `Save`, `StrokesChanged` (more below) |
| `DrawingAttributes` | class | The color, size and tip shape of a stroke. | `Color`, `Width`, `Height`, `StylusTip`, `IsHighlighter`, `FitToCurve`, `IgnorePressure` (more below) |
| `DrawingAttributeIds` | class | The ID numbers of the standard attributes. | `Color`, `StylusWidth`, `StylusHeight`, `StylusTip`, `IsHighlighter`, `StylusTipTransform`, `DrawingFlags` |
| `StylusTip` | enum | The shape of the pen tip. | Values: `Rectangle`, `Ellipse` |

<details>
<summary><code>Stroke</code> members</summary>

A `null` argument throws `ArgumentNullException`. Empty points throw `ArgumentException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `StylusPoints`, `DrawingAttributes` | property | `StylusPointCollection`, `DrawingAttributes` | The samples and the look of the line. Setting `StylusPoints` to an empty collection throws `ArgumentException`. |
| `Draw` | method | `void Draw(DrawingContext context)`, `void Draw(DrawingContext drawingContext, DrawingAttributes drawingAttributes)` | Draws the stroke. |
| `HitTest` | method | `bool HitTest(Point point)`, `bool HitTest(IEnumerable<Point> path, StylusShape stylusShape)`, `bool HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)`, `bool HitTest(Point point, double diameter)`, `bool HitTest(Rect bounds, int percentageWithinBounds)` | Says if a point, path, lasso or rectangle touches the stroke. A percentage outside 0 to 100 throws `ArgumentOutOfRangeException`. `HitTest` with a `StylusShape` throws it too, for a path point with a `NaN` coordinate. |
| `GetBounds` | method | `Rect GetBounds()` | The rectangle around the stroke. |
| `GetGeometry` | method | `Geometry GetGeometry()`, `Geometry GetGeometry(DrawingAttributes drawingAttributes)` | The outline as a geometry. |
| `GetBezierStylusPoints` | method | `StylusPointCollection GetBezierStylusPoints()` | The points of the smoothed curve. |
| `GetClipResult`, `GetEraseResult` | method | `StrokeCollection GetClipResult(IEnumerable<Point> lassoPoints)`, `StrokeCollection GetClipResult(Rect bounds)`, `StrokeCollection GetEraseResult(IEnumerable<Point> lassoPoints)`, `StrokeCollection GetEraseResult(Rect bounds)`, `StrokeCollection GetEraseResult(IEnumerable<Point> eraserPath, StylusShape eraserShape)` | The pieces inside, or left after erasing, as new strokes. An empty set of lasso points throws `ArgumentException`. `GetEraseResult` throws `ArgumentOutOfRangeException` for an eraser path point with a `NaN` coordinate. |
| `Transform` | method | `void Transform(Matrix transformMatrix, bool applyToStylusTip)` | Moves or scales the points, and optionally the tip. A matrix with no inverse, or with `NaN` or infinity, throws `ArgumentException`. |
| `Clone` | method | `Stroke Clone()` | Copies the stroke. |
| `AddPropertyData`, `GetPropertyData`, `RemovePropertyData`, `ContainsPropertyData`, `GetPropertyDataIds` | method | `void AddPropertyData(Guid propertyDataId, object propertyData)`, `object GetPropertyData(Guid propertyDataId)`, `void RemovePropertyData(Guid propertyDataId)`, `bool ContainsPropertyData(Guid propertyDataId)`, `Guid[] GetPropertyDataIds()` | Your own values, named by a `Guid`. |
| `Invalidated` | event | `EventHandler` | The stroke needs drawing again. |
| `StylusPointsChanged`, `StylusPointsReplaced` | event | `EventHandler`, `StylusPointsReplacedEventHandler` | The points changed, or a new list was set. |
| `DrawingAttributesChanged`, `DrawingAttributesReplaced` | event | `PropertyDataChangedEventHandler`, `DrawingAttributesReplacedEventHandler` | A look setting changed, or a new set was assigned. |
| `PropertyDataChanged` | event | `PropertyDataChangedEventHandler` | Your own data changed. |

</details>

<details>
<summary><code>StrokeCollection</code> members</summary>

A `null` argument throws `ArgumentNullException`.

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Add`, `Remove` | method | `void Add(StrokeCollection strokes)`, `void Remove(StrokeCollection strokes)` | Adds or removes several strokes. |
| `Replace` | method | `void Replace(Stroke strokeToReplace, StrokeCollection strokesToReplaceWith)`, `void Replace(StrokeCollection strokesToReplace, StrokeCollection strokesToReplaceWith)` | Swaps strokes for others. A stroke that is not in the collection throws `ArgumentException`. |
| `IndexOf` | method | `int IndexOf(Stroke stroke)` | The position of a stroke. |
| `HitTest` | method | `StrokeCollection HitTest(Point point)`, `StrokeCollection HitTest(IEnumerable<Point> path, StylusShape stylusShape)`, `StrokeCollection HitTest(IEnumerable<Point> lassoPoints, int percentageWithinLasso)`, `StrokeCollection HitTest(Point point, double diameter)`, `StrokeCollection HitTest(Rect bounds, int percentageWithinBounds)` | The strokes that a point, path, lasso or rectangle touches. `HitTest` with a `StylusShape` throws `ArgumentOutOfRangeException` for a path point with a `NaN` coordinate. |
| `Clip`, `Erase` | method | `void Clip(IEnumerable<Point> lassoPoints)`, `void Clip(Rect bounds)`, `void Erase(IEnumerable<Point> lassoPoints)`, `void Erase(Rect bounds)`, `void Erase(IEnumerable<Point> eraserPath, StylusShape eraserShape)` | Keeps, or removes, what is inside a lasso or rectangle. `Erase` with a `StylusShape` throws `ArgumentOutOfRangeException` for an eraser path point with a `NaN` coordinate. |
| `Draw` | method | `void Draw(DrawingContext context)` | Draws every stroke. |
| `GetBounds` | method | `Rect GetBounds()` | The rectangle around all strokes. |
| `Transform` | method | `void Transform(Matrix transformMatrix, bool applyToStylusTip)` | Moves or scales every stroke. |
| `Save` | method | `void Save(Stream stream)`, `void Save(Stream stream, bool compress)` | Writes ISF to a stream. A stream you cannot write throws `ArgumentException`. |
| `Clone` | method | `StrokeCollection Clone()` | Copies the collection. |
| `InkSerializedFormat` | field | `string` | The clipboard format name: `Ink Serialized Format`. |
| `AddPropertyData`, `GetPropertyData`, `RemovePropertyData`, `ContainsPropertyData`, `GetPropertyDataIds` | method | `void AddPropertyData(Guid propertyDataId, object propertyData)`, `object GetPropertyData(Guid propertyDataId)`, `void RemovePropertyData(Guid propertyDataId)`, `bool ContainsPropertyData(Guid propertyDataId)`, `Guid[] GetPropertyDataIds()` | Your own values on the collection. |
| `GetIncrementalStrokeHitTester`, `GetIncrementalLassoHitTester` | method | `IncrementalStrokeHitTester GetIncrementalStrokeHitTester(StylusShape eraserShape)`, `IncrementalLassoHitTester GetIncrementalLassoHitTester(int percentageWithinLasso)` | Makes a tester for a moving eraser or lasso. `GetIncrementalLassoHitTester` throws `ArgumentOutOfRangeException` for a percentage outside 0 to 100. |
| `StrokesChanged`, `PropertyDataChanged` | event | `StrokeCollectionChangedEventHandler`, `PropertyDataChangedEventHandler` | Strokes or your own data changed. |

</details>

<details>
<summary><code>DrawingAttributes</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `Color` | property | `Color` | The ink color. Default: black. |
| `Width`, `Height` | property | `double` | The tip size. Default: about 2. A value outside the limits throws `ArgumentOutOfRangeException`. |
| `MinWidth`, `MaxWidth`, `MinHeight`, `MaxHeight` | field | `double` | The size limits. |
| `StylusTip` | property | `StylusTip` | The tip shape. Default: `Ellipse`. An undefined value throws `InvalidEnumArgumentException`. |
| `StylusTipTransform` | property | `Matrix` | A matrix that turns or stretches the tip. A matrix with no inverse or with a translation throws `ArgumentException`. |
| `FitToCurve` | property | `bool` | Smooths the line. Default: `false`. |
| `IgnorePressure` | property | `bool` | Draws one width however hard you press. Default: `false`. |
| `IsHighlighter` | property | `bool` | Draws see-through, like a highlighter. Default: `false`. |
| `AddPropertyData`, `GetPropertyData`, `RemovePropertyData`, `ContainsPropertyData`, `GetPropertyDataIds` | method | `void AddPropertyData(Guid propertyDataId, object propertyData)`, `object GetPropertyData(Guid propertyDataId)`, `void RemovePropertyData(Guid propertyDataId)`, `bool ContainsPropertyData(Guid propertyDataId)`, `Guid[] GetPropertyDataIds()` | Your own values on the attributes. |
| `Clone` | method | `DrawingAttributes Clone()` | Copies the attributes. |
| `AttributeChanged`, `PropertyDataChanged` | event | `PropertyDataChangedEventHandler` | A setting or your own data changed. |

</details>

`Save` writes strokes in Ink Serialized Format (ISF), a binary ink format. `new StrokeCollection(stream)` reads it back. See [Save and load ink](../documents/ink.md#save-and-load-ink).

### Extra data on a stroke

You can attach your own values to a stroke, a collection or drawing attributes. Each value uses a `Guid` as its name. Call `AddPropertyData`, `GetPropertyData` and `RemovePropertyData`.

```csharp
using System.Windows.Ink;

var authorId = new Guid("1f0b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d");
stroke.AddPropertyData(authorId, "Sam");
```

## Pen shapes

A `StylusShape` describes the tip that you use to erase or test strokes.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StylusShape` | abstract class | The base class for a tip shape. | `Width`, `Height`, `Rotation` |
| `EllipseStylusShape` | class | A round or oval tip. | `new EllipseStylusShape(width, height)` |
| `RectangleStylusShape` | class | A square or rectangular tip. | `new RectangleStylusShape(width, height)` |

## Testing which strokes are hit

For one test, call `HitTest` on a stroke or collection. For a moving eraser or lasso, use an incremental hit tester. A tester takes points one at a time and raises an event when something changes. Get one from `StrokeCollection.GetIncrementalStrokeHitTester` or `GetIncrementalLassoHitTester`.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `IncrementalHitTester` | abstract class | The base class for the two testers. | `AddPoint`, `AddPoints`, `EndHitTesting`, `IsValid` |
| `IncrementalStrokeHitTester` | class | Finds strokes under a moving tip, such as an eraser. | `StrokeHit` |
| `IncrementalLassoHitTester` | class | Finds strokes inside a lasso that the user draws. | `SelectionChanged` |
| `StrokeHitEventArgs` | class | Says which stroke the tip hit. | `HitStroke`, `GetPointEraseResults` |
| `StrokeHitEventHandler` | delegate | Handles `StrokeHit`. | Takes the sender and `StrokeHitEventArgs`. |
| `LassoSelectionChangedEventArgs` | class | Says which strokes entered or left the lasso. | `SelectedStrokes`, `DeselectedStrokes` |
| `LassoSelectionChangedEventHandler` | delegate | Handles `SelectionChanged`. | Takes the sender and `LassoSelectionChangedEventArgs`. |

<details>
<summary><code>IncrementalHitTester</code> members that throw</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AddPoint` | method | `(Point point)` → `void` | Moves the tip to one more point. Throws `InvalidOperationException` after `EndHitTesting`, and `ArgumentException` for no points. |
| `AddPoints` | method | `(IEnumerable<Point> points)` → `void`<br>`(StylusPointCollection stylusPoints)` → `void` | Moves the tip along the points. Throws `ArgumentException` when there are no points and `InvalidOperationException` after `EndHitTesting`. |

</details>

Call `EndHitTesting` when the user lifts the pen.

## Gesture recognition

A gesture is a shape that means a command, such as scratching out a word. This is an older Tablet PC feature that RPF keeps for WPF code. A button is usually a clearer choice. See [Recognize gestures](../documents/ink.md#recognize-gestures).

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `GestureRecognizer` | class | Reads one or two strokes and names the shape. | `SetEnabledGestures`, `Recognize`, `IsRecognizerAvailable`, `Dispose` |
| `GestureRecognitionResult` | class | One possible answer. | `ApplicationGesture`, `RecognitionConfidence` |
| `ApplicationGesture` | enum | The shapes RPF can name. | See the values below. |
| `RecognitionConfidence` | enum | How sure the recognizer is. | Values: `Strong`, `Intermediate`, `Poor` |


<details>
<summary><code>GestureRecognizer</code> members</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `GestureRecognizer` | constructor | `()`<br>`(IEnumerable<ApplicationGesture> enabledApplicationGestures)` | Creates a recognizer. It throws `ArgumentException` for an empty, repeated or unknown list. On Windows, it throws `InvalidOperationException` when the system recognizer fails. |
| `IsRecognizerAvailable` | property | `bool`, get | Whether this system can recognize shapes. Throws `ObjectDisposedException` after `Dispose`. |
| `GestureRecognizer` | constructor | `GestureRecognizer()`, `GestureRecognizer(IEnumerable<ApplicationGesture> enabledApplicationGestures)` | The `GestureRecognizer` constructor throws `ArgumentException` for a list that `SetEnabledGestures` rejects. |
| `GetEnabledGestures` | method | `()` → `ReadOnlyCollection<ApplicationGesture>` | The shapes it looks for. Throws `ObjectDisposedException` after `Dispose` and `InvalidOperationException` with no recognizer. |
| `SetEnabledGestures` | method | `(IEnumerable<ApplicationGesture> applicationGestures)` → `void` | Chooses the shapes. Throws `ObjectDisposedException` after `Dispose` and `InvalidOperationException` with no recognizer. `SetEnabledGestures` throws `ArgumentException` for an empty list, a repeated or unknown gesture, or `AllGestures` with others. |
| `Recognize` | method | `(StrokeCollection strokes)` → `ReadOnlyCollection<GestureRecognitionResult>` | Names the shape. Throws `ObjectDisposedException` after `Dispose` and `InvalidOperationException` with no recognizer. |

</details>

<details>
<summary><code>ApplicationGesture</code> values</summary>

| Member | Kind | Type or signature | What it does |
| --- | --- | --- | --- |
| `AllGestures` | value | `0` | Asks for every shape. |
| `NoGesture` | value | `61440` | No shape was found. |
| `ScratchOut` | value | `61441` | A scribble that means delete. |
| `Triangle`, `Square`, `Star` | value | `61442`, `61443`, `61444` | Closed shapes. |
| `Check`, `Exclamation` | value | `61445`, `61604` | A check mark or an exclamation mark. |
| `Curlicue`, `DoubleCurlicue` | value | `61456`, `61457` | One or two loops. |
| `Circle`, `DoubleCircle`, `SemicircleLeft`, `SemicircleRight` | value | `61472`, `61473`, `61480`, `61481` | Circles and half circles. |
| `ChevronUp`, `ChevronDown`, `ChevronLeft`, `ChevronRight` | value | `61488`, `61489`, `61490`, `61491` | A pointed corner facing that way. |
| `ArrowUp`, `ArrowDown`, `ArrowLeft`, `ArrowRight` | value | `61496`, `61497`, `61498`, `61499` | An arrow pointing that way. |
| `Up`, `Down`, `Left`, `Right` | value | `61528`, `61529`, `61530`, `61531` | A straight flick that way. |
| `UpDown`, `DownUp`, `LeftRight`, `RightLeft` | value | `61536`, `61537`, `61538`, `61539` | Go one way, then back. |
| `UpLeft`, `UpRight`, `DownLeft`, `DownRight`, `LeftUp`, `LeftDown`, `RightUp`, `RightDown` | value | `61544`, `61545`, `61546`, `61547`, `61548`, `61549`, `61550`, `61551` | Two strokes joined at a corner. |
| `UpLeftLong`, `UpRightLong`, `DownLeftLong`, `DownRightLong` | value | `61540`, `61541`, `61542`, `61543` | The same, with a longer second part. |
| `Tap`, `DoubleTap` | value | `61680`, `61681` | One or two taps. |

</details>

> [!IMPORTANT]
> **Limit: RPF reads shapes, not words.** It does not turn handwriting into text.

`Recognize` throws `ArgumentException` for more than two strokes. Results can differ between Windows and other systems. See [the limits](../documents/ink.md#limits).

## Change events

These types tell you that a stroke, collection or set of attributes changed.

| Type | Kind | What it is for | Main members |
| --- | --- | --- | --- |
| `StrokeCollectionChangedEventArgs` | class | Lists strokes added and removed. | `Added`, `Removed` |
| `StrokeCollectionChangedEventHandler` | delegate | Handles `StrokesChanged`. | Takes the sender and `StrokeCollectionChangedEventArgs`. |
| `StylusPointsReplacedEventArgs` | class | Says a stroke got a new set of points. | `NewStylusPoints`, `PreviousStylusPoints` |
| `StylusPointsReplacedEventHandler` | delegate | Handles `StylusPointsReplaced`. | Takes the sender and `StylusPointsReplacedEventArgs`. |
| `DrawingAttributesReplacedEventArgs` | class | Says a stroke got new drawing attributes. | `NewDrawingAttributes`, `PreviousDrawingAttributes` |
| `DrawingAttributesReplacedEventHandler` | delegate | Handles `DrawingAttributesReplaced`. | Takes the sender and `DrawingAttributesReplacedEventArgs`. |
| `PropertyDataChangedEventArgs` | class | Says a custom value or attribute changed. Its constructor throws `ArgumentException` when the new and previous values are both `null`. | `PropertyGuid`, `NewValue`, `PreviousValue` |
| `PropertyDataChangedEventHandler` | delegate | Handles `AttributeChanged` and `PropertyDataChanged`. | Takes the sender and `PropertyDataChangedEventArgs`. |
