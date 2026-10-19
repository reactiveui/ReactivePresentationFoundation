# Gesture recognition results

`System.Windows.Ink.GestureRecognitionResult` represents one gesture-recognition result. It exposes the recognized `ApplicationGesture` and its `RecognitionConfidence`:

```csharp
void Inspect(GestureRecognitionResult result)
{
    ApplicationGesture gesture = result.ApplicationGesture;
    RecognitionConfidence confidence = result.RecognitionConfidence;
}
```

WPF creates instances through its gesture-recognition pipeline. The type has no public constructor or mutating member. This compatibility addition supplies the passive result surface only; it does not add a recognizer, native ink integration, or a new way to produce results.

Both properties preserve the exact enum values supplied by the internal producer, including values outside the currently defined enum members.
