// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A gesture that the managed recognizer found in the strokes, with the error of the match.</summary>
internal readonly record struct GestureCandidate
{
    /// <summary>The largest error a candidate can have and still be reported.</summary>
    internal const double MaximumError = 1;

    /// <summary>Initializes a new instance of the <see cref="GestureCandidate"/> struct.</summary>
    /// <param name="gesture">The gesture.</param>
    /// <param name="error">The error, which is zero for a perfect match and one at the limit.</param>
    internal GestureCandidate(ApplicationGesture gesture, double error)
    {
        Gesture = gesture;
        Error = error;
    }

    /// <summary>Gets the gesture.</summary>
    internal ApplicationGesture Gesture { get; }

    /// <summary>Gets the error of the match.</summary>
    internal double Error { get; }

    /// <summary>Adds a candidate to a list when its error is within the limit.</summary>
    /// <param name="candidates">The list.</param>
    /// <param name="gesture">The gesture.</param>
    /// <param name="error">The error of the match.</param>
    internal static void Add(List<GestureCandidate> candidates, ApplicationGesture gesture, double error)
    {
        if (error <= MaximumError)
        {
            candidates.Add(new(gesture, error));
        }
    }
}
