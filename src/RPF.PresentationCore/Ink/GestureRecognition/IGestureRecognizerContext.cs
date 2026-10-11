// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Recognizes application gestures in strokes with a set of enabled gestures.</summary>
internal interface IGestureRecognizerContext : IDisposable
{
    /// <summary>Enables the given gestures, which the caller has verified.</summary>
    /// <param name="enabledGestures">The gestures, which are <see cref="ApplicationGesture.AllGestures"/> alone or a list without duplicates.</param>
    /// <exception cref="InvalidOperationException">The engine refused the gestures.</exception>
    void SetEnabledGestures(ApplicationGesture[] enabledGestures);

    /// <summary>Recognizes gestures in at most two strokes.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <returns>The recognized gestures ordered from the most to the least confident, or an empty array when there are no strokes.</returns>
    /// <exception cref="InvalidOperationException">The engine failed.</exception>
    GestureRecognitionResult[] Recognize(StrokeCollection strokes);
}
