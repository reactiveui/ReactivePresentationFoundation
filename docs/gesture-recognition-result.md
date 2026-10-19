# Gesture recognition results

> **Status:** The passive managed `GestureRecognitionResult` carrier passed the retained parity gates at source base `9e6437862e2ccd993010d917df9a687dec515d72`. This documentation overlay is prepared against main `b7d53933082c95a1d3bded0bfaf7d0617aa49d05` for integration with the separately reviewed product and test files.

`System.Windows.Ink.GestureRecognitionResult` represents one gesture-recognition result in `PresentationCore.dll`. It exposes the recognized `ApplicationGesture` and its `RecognitionConfidence`:

```csharp
using System.Windows.Ink;

static void Inspect(GestureRecognitionResult result)
{
    ApplicationGesture gesture = result.ApplicationGesture;
    RecognitionConfidence confidence = result.RecognitionConfidence;
}
```

The type has no public constructor or mutating member. WPF creates instances through its gesture-recognition pipeline. This RPF slice supplies the result carrier only; it does not add `GestureRecognizer`, native ink recognition, or another way for application code to create results.

## Stored values

The internal constructor accepts `(RecognitionConfidence confidence, ApplicationGesture gesture)`. The carrier stores both values directly, and each public getter returns its matching value. It does not validate, normalize, clamp, or swap the enum values. Undefined values and the full signed `Int32` range are preserved.

The public type is unsealed and derives directly from `System.Object`. It implements no interfaces. Its selected WPF 10.0.13 runtime shape has one internal constructor and two private mutable instance fields, `_confidence` and `_gesture`.

## Retained validation

The [sealed 42-file parity packet](../validation/GestureRecognitionResultParityV3953/README.md) has manifest SHA-256 `e44f79463b32109c5c4eeb0690d555e3650da57630a784dfba054125fedce62f`. It records strict zero-warning owner builds for `net8.0`, `net9.0`, `net10.0`, and `net11.0`; 7/7 focused tests; 12/12 selected executable lines with no branch points; exact public reference metadata and complete selected runtime shape; matching symbolic constructor/getter IL; 12/12 rejected contract mutations; and a caller compiled against the official WPF 10.0.13 reference assembly that bound to the candidate and read both properties.

The [current-main admission record](../validation/GestureRecognitionResultParityV3953/records/current-main-v3963/README.md) repeats the strict four-target build, focused behavior, coverage, metadata, mutation, caller, project-inclusion, and package checks at integration base `b7d53933082c95a1d3bded0bfaf7d0617aa49d05`.

The retained package contains `PresentationCore.dll` for all four target frameworks. Each packaged assembly byte-matches its corresponding strict-build assembly. The carrier adds no resource key, localization string, native asset, configuration, trimming descriptor, or generated schema entry.

## Scope

Acceptance is limited to the carrier surface, direct storage behavior, selected metadata and IL, the recorded caller, and the recorded package actors. It does not establish a gesture recognizer, stroke collection, recognition configuration, native recognizer lifetime, platform ink behavior, or official Windows runtime execution.
