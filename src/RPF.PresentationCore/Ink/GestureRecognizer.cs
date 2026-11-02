// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Recognizes application gestures in ink. This platform has no handwriting recognizer, so no gesture is recognized.</summary>
public sealed class GestureRecognizer : DependencyObject, IDisposable
{
    /// <summary>Stores the gestures that are enabled.</summary>
    private readonly List<ApplicationGesture> _enabled = [];

    /// <summary>Stores whether the recognizer has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="GestureRecognizer"/> class with no gestures enabled.</summary>
    public GestureRecognizer()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GestureRecognizer"/> class with the gestures provided enabled.</summary>
    /// <param name="enabledApplicationGestures">The gestures to enable, which must not be null.</param>
    public GestureRecognizer(IEnumerable<ApplicationGesture> enabledApplicationGestures) => SetEnabledGestures(enabledApplicationGestures);

    /// <summary>Gets whether a gesture recognizer is available, which none is on this platform.</summary>
    public bool IsRecognizerAvailable => false;

    /// <summary>Releases the recognizer.</summary>
    public void Dispose() => _disposed = true;

    /// <summary>Gets the gestures that are enabled.</summary>
    /// <returns>The enabled gestures.</returns>
    public ReadOnlyCollection<ApplicationGesture> GetEnabledGestures()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _enabled.AsReadOnly();
    }

    /// <summary>Recognizes gestures in strokes. With no recognizer available, no gesture is recognized.</summary>
    /// <param name="strokes">The strokes to recognize, which must not be null.</param>
    /// <returns>The recognized gestures, which is always empty on this platform.</returns>
    public ReadOnlyCollection<GestureRecognitionResult> Recognize(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        ObjectDisposedException.ThrowIf(_disposed, this);
        return new List<GestureRecognitionResult>().AsReadOnly();
    }

    /// <summary>Sets the gestures that are enabled.</summary>
    /// <param name="applicationGestures">The gestures to enable, which must not be null.</param>
    public void SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        ArgumentNullException.ThrowIfNull(applicationGestures);
        ObjectDisposedException.ThrowIf(_disposed, this);
        _enabled.Clear();
        _enabled.AddRange(applicationGestures);
    }
}

#nullable restore annotations
