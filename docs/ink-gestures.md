# Ink gesture recognition

`System.Windows.Ink.GestureRecognizer` recognizes the `ApplicationGesture` set in one or two strokes, and `InkCanvas` uses it in the `GestureOnly` and `InkAndGesture` modes. The public surface is the one of WPF 11. Which recognizer answers is chosen once per process:

| System | Recognizer |
| --- | --- |
| Windows with the Tablet PC component (`mshwgst.dll`) | The recognizer of the component, as WPF uses it. |
| Windows without the component, Linux, macOS | A recognizer written in C#, described below. |

`GestureRecognizer.IsRecognizerAvailable` is therefore true on every system. The members keep the exceptions of WPF for the case that no recognizer exists: `GetEnabledGestures`, `SetEnabledGestures` and `Recognize` throw `InvalidOperationException`, and the constructors only validate the gestures. The tests make that case with an engine that has no recognizer.

## Validation of the enabled gestures

`SetEnabledGestures` and the constructor follow WPF: the list must not be null or empty, must not repeat a gesture, must contain only defined values, and may contain `AllGestures` only alone. `NoGesture` is a valid member of the list. The enabled gestures change only when the recognizer accepted them.

## The recognizer of Windows

The library path is read from `HKEY_LOCAL_MACHINE\SOFTWARE\MICROSOFT\TPG\SYSTEM RECOGNIZERS\{BED9A940-7D48-48E3-9A68-F4887A5A1B2E}`, value `RECOGNIZER DLL`. The library is loaded with `NativeLibrary` and its exports are called through function pointers, so no reflection and no marshalling stub is needed and the code is compatible with Native AOT. The calls are the ones of WPF: `CreateRecognizer`, `CreateContext`, `SetEnabledUnicodeRanges` (all gestures are the range of 256 characters from `0xF000`), `ResetContext`, `AddStroke` (positions in HIMETRIC units and the pressure, with the description of the packet), `EndInkInput`, `Process`, then `GetAlternateList` with `GetString` and `GetConfidenceLevel`, or, when the library has no `GetAlternateList`, the lattice that `GetLatticePtr` returns, which is read at the offsets of the native structures: the best result columns, the elements of type character and the `GUID_CONFIDENCELEVEL` property of each element. When the registry value, the library or one of its required exports is missing, the managed recognizer is used.

The calls are behind an internal interface. The tests of the lattice reading, of the packets and of the enabled ranges run on every system against a stand-in that lays the structures out in unmanaged memory.

## The managed recognizer

The recognizer works on the positions of the strokes in device independent units. It has no time, so a gesture that WPF's recognizer tells apart by timing is told apart by size and shape only. A match gets an error where 0 is a perfect match and 1 is the limit of what is accepted; the error is the weighted distance of the stroke from the ideal shape.

1. A stroke whose bounding diagonal is at most 6 units is a tap. Two such strokes next to each other are a double tap. A stroke between 6 and 12 units is no gesture.
2. Strokes of straight legs are simplified with the Ramer-Douglas-Peucker method (tolerance of a tenth of the diagonal on 64 samples). The legs and the angles between them decide the lines (`Up`, `Down`, `Left`, `Right`), the reversals (`UpDown`, `DownUp`, `LeftRight`, `RightLeft`), the corners (the eight `UpLeft` to `RightDown` and the four long ones), the four chevrons and the check. Each rule has an ideal range and a hard range for the length ratios and the angles, which gives the error.
3. A zigzag of at least three reversals that stays in a narrow band is a scratch-out. A line with a dot below it, as two strokes, is an exclamation mark.
4. Closed and curved shapes are matched against templates. The stroke is normalized to a unit box and resampled to 64 positions. The templates are the circle, the double circle (a spiral), the triangle, the square, the star, the two semicircles, the curlicue and double curlicue, and the four arrows. Each template has variants for the start position and the direction of a ring, the mirror images of a curlicue, and the order of the two sides of an arrow head. The stroke is turned by up to 20 degrees in steps of 5 and the mean distance of the positions is the error; a template is accepted up to a mean distance of 0.16. Shapes with an aspect ratio far from the template or an open ring where the template is closed are refused before matching. A square or an arrow in two strokes is joined (all eight orders and directions of the two strokes are tried) and matched the same way.
5. The matches of the enabled gestures are ordered by error. At most three different gestures are reported, and a gesture is only reported when its error is within 0.3 of the best. The confidence is `Strong` up to an error of 0.45, `Intermediate` up to 0.75 and `Poor` above. When nothing matches, the result is `NoGesture` with `Strong` confidence.

## Limits

- The shapes of the semicircles and the curlicues are an approximation of what the recognizer of the Tablet PC accepts. Which direction `SemicircleLeft` and `SemicircleRight` stand for, and how deep the loops of a curlicue are, was not compared with the recognizer of Windows.
- A stroke that is turned by more than 20 degrees is not recognized as a closed shape; the lines and the corners are not affected, as they are told apart by direction.
- The thresholds were chosen with synthetic strokes (`tests/RPF.Presentation.Tests/GestureShapes.cs`) and not with ink of people. They are constants of the classes in `src/RPF.PresentationCore/Ink/GestureRecognition`.
- There is no timing, so a double tap does not depend on the time between the taps, and a slow and a fast stroke are the same.
- At most 10,000 stylus points of a stroke are used. A stroke without stylus points cannot be recognized and throws `InvalidOperationException`.
- The recognizer is compatible with Native AOT: it uses no reflection, no LINQ and no regular expressions. The tests that make the case of a system without a recognizer replace the engine through reflection, which is test code only.

## Where the code is

- `src/RPF.PresentationCore/Ink/GestureRecognizer.cs` is the public type. It holds a context that an engine creates.
- `src/RPF.PresentationCore/Ink/GestureRecognition` holds the engine seam (`IGestureRecognizerEngine`, `GestureRecognizerEngines`), the validation, the managed recognizer (`Managed*`, `Gesture*Rules`, `GestureTemplate*`) and the native one (`Native*`, `MshwgstApi`, and the structures of the library).
- `InkCanvas` raises `Gesture` after the stroke was collected by the pen. In `InkAndGesture` a gesture that is cancelled keeps the stroke as ink and `StrokeCollected` follows `Gesture`; in `GestureOnly` the stroke is never added.

Verified on Linux. Not verified on Windows or macOS.
