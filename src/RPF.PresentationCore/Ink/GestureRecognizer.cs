// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/GestureRecognizer.cs.
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>
/// Recognizes application gestures in ink. WPF recognizes gestures with the handwriting recognizer of Windows and reports that none is available
/// without it. RPF has no recognizer on any platform, so it behaves as WPF does without one: <see cref="IsRecognizerAvailable"/> is false and the
/// members that need a recognizer throw <see cref="InvalidOperationException"/>.
/// </summary>
public sealed class GestureRecognizer : DependencyObject, IDisposable
{
    /// <summary>The largest number of strokes a gesture can have.</summary>
    private const int MaximumStrokes = 2;

    /// <summary>Stores whether the recognizer has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="GestureRecognizer"/> class with all gestures enabled.</summary>
    public GestureRecognizer()
        : this([ApplicationGesture.AllGestures])
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GestureRecognizer"/> class with the gestures provided enabled.</summary>
    /// <param name="enabledApplicationGestures">The gestures to enable, which must not be null or empty, must not repeat a gesture and may contain AllGestures only alone.</param>
    /// <exception cref="ArgumentNullException">The gestures are null.</exception>
    /// <exception cref="ArgumentException">The gestures are empty, not defined, repeated, or combine AllGestures with others.</exception>
    public GestureRecognizer(IEnumerable<ApplicationGesture> enabledApplicationGestures) => VerifyGestures(enabledApplicationGestures);

    /// <summary>Gets whether a gesture recognizer is available, which none is.</summary>
    /// <exception cref="ObjectDisposedException">The recognizer was disposed.</exception>
    public bool IsRecognizerAvailable
    {
        get
        {
            VerifyAccess();
            ObjectDisposedException.ThrowIf(_disposed, this);
            return false;
        }
    }

    /// <summary>Releases the recognizer.</summary>
    public void Dispose()
    {
        VerifyAccess();
        _disposed = true;
    }

    /// <summary>Gets the gestures that are enabled.</summary>
    /// <returns>The enabled gestures.</returns>
    /// <exception cref="InvalidOperationException">No recognizer is available.</exception>
    public ReadOnlyCollection<ApplicationGesture> GetEnabledGestures()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        throw RecognizerNotAvailable();
    }

    /// <summary>Recognizes gestures in strokes.</summary>
    /// <param name="strokes">The strokes to recognize, which must not be null and have at most two strokes.</param>
    /// <returns>The recognized gestures.</returns>
    /// <exception cref="ArgumentNullException">The strokes are null.</exception>
    /// <exception cref="ArgumentException">There are more than two strokes.</exception>
    /// <exception cref="InvalidOperationException">No recognizer is available.</exception>
    public ReadOnlyCollection<GestureRecognitionResult> Recognize(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count > MaximumStrokes)
        {
            throw new ArgumentException("Maximum number of strokes is two.", nameof(strokes));
        }

        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        throw RecognizerNotAvailable();
    }

    /// <summary>Sets the gestures that are enabled.</summary>
    /// <param name="applicationGestures">The gestures to enable.</param>
    /// <exception cref="InvalidOperationException">No recognizer is available.</exception>
    public void SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        throw RecognizerNotAvailable();
    }

    /// <summary>Checks a list of gestures to enable as WPF does before it hands them to the recognizer.</summary>
    /// <param name="applicationGestures">The gestures.</param>
    private static void VerifyGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        ArgumentNullException.ThrowIfNull(applicationGestures);
        var gestures = new List<ApplicationGesture>();
        foreach (var gesture in applicationGestures)
        {
            if (!Enum.IsDefined(gesture))
            {
                throw new ArgumentException("The specified ApplicationGesture is not valid.", nameof(applicationGestures));
            }

            if (gestures.Contains(gesture))
            {
                throw new ArgumentException("Duplicate ApplicationGesture values are not allowed.", nameof(applicationGestures));
            }

            gestures.Add(gesture);
        }

        if (gestures.Count == 0)
        {
            throw new ArgumentException("The ApplicationGesture array must contain at least one member.", nameof(applicationGestures));
        }

        if (gestures.Count <= 1 || !gestures.Contains(ApplicationGesture.AllGestures))
        {
            return;
        }

        throw new ArgumentException("If AllGestures is specified, it must be the only ApplicationGesture in the ApplicationGesture array.", nameof(applicationGestures));
    }

    /// <summary>Creates the exception for a member that needs a recognizer.</summary>
    /// <returns>The exception.</returns>
    private static InvalidOperationException RecognizerNotAvailable() => new("No gesture recognizer is available on the system.");
}

#nullable restore annotations
