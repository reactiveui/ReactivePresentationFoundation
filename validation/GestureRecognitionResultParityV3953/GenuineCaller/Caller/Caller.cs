using System.Windows.Ink;

namespace GenuineGestureRecognitionResultCaller;

/// <summary>Caller compiled only against the official WPF 10.0.13 reference owner.</summary>
public static class Caller
{
    /// <summary>Reads both public carrier properties.</summary>
    /// <param name="value">The carrier supplied by the host.</param>
    /// <returns>The two raw enum values.</returns>
    public static int[] Observe(GestureRecognitionResult value) => [(int)value.RecognitionConfidence, (int)value.ApplicationGesture];
}
