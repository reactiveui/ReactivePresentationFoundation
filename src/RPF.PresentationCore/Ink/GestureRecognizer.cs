// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/GestureRecognizer.cs.
using System.Collections.Generic;
using System.Collections.ObjectModel;
using MS.Internal.Ink.GestureRecognition;

namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>
/// Recognizes application gestures in ink. On Windows with the Tablet PC component installed it uses the gesture recognizer of the component, as WPF does. On every other system
/// it uses a recognizer that is written in C# (see docs/documents/ink.md), so <see cref="IsRecognizerAvailable"/> is true everywhere unless the process has no recognizer at all.
/// </summary>
public sealed class GestureRecognizer : DependencyObject, IDisposable
{
    /// <summary>The largest number of strokes a gesture can have.</summary>
    private const int MaximumStrokes = 2;

    /// <summary>The gestures that are enabled, or null before they were set.</summary>
    private ApplicationGesture[] _enabledGestures;

    /// <summary>The context of the recognizer, or null when there is no recognizer or after the recognizer was disposed.</summary>
    private IGestureRecognizerContext _context;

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
    public GestureRecognizer(IEnumerable<ApplicationGesture> enabledApplicationGestures)
        : this(GestureRecognizerEngines.Current, enabledApplicationGestures)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GestureRecognizer"/> class that recognizes with an engine.</summary>
    /// <param name="engine">The engine.</param>
    /// <param name="enabledApplicationGestures">The gestures to enable.</param>
    internal GestureRecognizer(IGestureRecognizerEngine engine, IEnumerable<ApplicationGesture> enabledApplicationGestures)
    {
        _context = engine.CreateContext();
        if (_context is null)
        {
            // Without a recognizer the gestures are only verified, as there is no way to use them.
            _ = ApplicationGestureValidator.GetApplicationGestureArrayAndVerify(enabledApplicationGestures);
            return;
        }

        SetEnabledGestures(enabledApplicationGestures);
    }

    /// <summary>Gets whether a gesture recognizer is available.</summary>
    /// <exception cref="ObjectDisposedException">The recognizer was disposed.</exception>
    public bool IsRecognizerAvailable
    {
        get
        {
            VerifyAccess();
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _context is not null;
        }
    }

    /// <summary>Releases the recognizer.</summary>
    public void Dispose()
    {
        VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _context?.Dispose();
        _context = null;
        _disposed = true;
    }

    /// <summary>Gets the gestures that are enabled.</summary>
    /// <returns>The enabled gestures.</returns>
    /// <exception cref="InvalidOperationException">No recognizer is available.</exception>
    public ReadOnlyCollection<ApplicationGesture> GetEnabledGestures()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        VerifyRecognizerAvailable();
        _enabledGestures ??= [];
        return new(_enabledGestures);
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
        VerifyRecognizerAvailable();
        return new(_context.Recognize(strokes));
    }

    /// <summary>Sets the gestures that are enabled.</summary>
    /// <param name="applicationGestures">The gestures to enable.</param>
    /// <exception cref="InvalidOperationException">No recognizer is available.</exception>
    /// <exception cref="ArgumentNullException">The gestures are null.</exception>
    /// <exception cref="ArgumentException">The gestures are empty, not defined, repeated, or combine AllGestures with others.</exception>
    public void SetEnabledGestures(IEnumerable<ApplicationGesture> applicationGestures)
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(_disposed, this);
        VerifyRecognizerAvailable();
        var enabledGestures = ApplicationGestureValidator.GetApplicationGestureArrayAndVerify(applicationGestures);
        _context.SetEnabledGestures(enabledGestures);

        // The state changes only when the recognizer accepted the gestures.
        _enabledGestures = enabledGestures;
    }

    /// <summary>Throws when there is no recognizer.</summary>
    /// <exception cref="InvalidOperationException">No recognizer is available.</exception>
    private void VerifyRecognizerAvailable()
    {
        if (_context is null)
        {
            throw new InvalidOperationException("No gesture recognizer is available on the system.");
        }
    }
}

#nullable restore annotations
