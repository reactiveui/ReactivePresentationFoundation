// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/GestureRecognizer/NativeRecognizer.cs.
using System.Windows.Ink;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>Verifies the list of gestures that a recognizer is enabled for.</summary>
internal static class ApplicationGestureValidator
{
    /// <summary>Checks a list of gestures and copies it.</summary>
    /// <param name="applicationGestures">The gestures.</param>
    /// <returns>A copy of the gestures.</returns>
    /// <exception cref="ArgumentNullException">The list is null.</exception>
    /// <exception cref="ArgumentException">The list is empty, has a gesture that is not defined or a duplicate, or combines AllGestures with other gestures.</exception>
    internal static ApplicationGesture[] GetApplicationGestureArrayAndVerify(IEnumerable<ApplicationGesture> applicationGestures)
    {
        ArgumentNullException.ThrowIfNull(applicationGestures);
        var gestures = new List<ApplicationGesture>();
        var foundAllGestures = false;
        foreach (var gesture in applicationGestures)
        {
            if (!Enum.IsDefined(gesture))
            {
                throw new ArgumentException("The specified ApplicationGesture is not valid.", nameof(applicationGestures));
            }

            foundAllGestures |= gesture == ApplicationGesture.AllGestures;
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

        if (foundAllGestures && gestures.Count != 1)
        {
            throw new ArgumentException("If AllGestures is specified, it must be the only ApplicationGesture in the ApplicationGesture array.", nameof(applicationGestures));
        }

        return gestures.ToArray();
    }

    /// <summary>Determines whether a gesture is among the enabled gestures.</summary>
    /// <param name="enabledGestures">The enabled gestures.</param>
    /// <param name="gesture">The gesture.</param>
    /// <returns><see langword="true"/> when the gesture is enabled.</returns>
    internal static bool IsEnabled(ApplicationGesture[] enabledGestures, ApplicationGesture gesture)
    {
        for (var index = 0; index < enabledGestures.Length; index++)
        {
            var enabled = enabledGestures[index];
            if (enabled == ApplicationGesture.AllGestures || enabled == gesture)
            {
                return true;
            }
        }

        return false;
    }
}
