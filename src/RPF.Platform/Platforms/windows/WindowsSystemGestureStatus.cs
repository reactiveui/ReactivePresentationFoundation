// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/InterOp/HwndStylusInputProvider.cs.
namespace RPF.Platform.Windows;

/// <summary>Converts the system gesture features that an element leaves on to the answer of <c>WM_TABLET_QUERYSYSTEMGESTURESTATUS</c>.</summary>
internal static class WindowsSystemGestureStatus
{
    /// <summary>The WM_TABLET_QUERYSYSTEMGESTURESTATUS message, which is the tablet message base plus twelve.</summary>
    internal const uint Message = 0x02CC;

    /// <summary>The answer bit that turns the press and hold gesture off.</summary>
    internal const uint PressAndHoldDisabled = 0x00000001;

    /// <summary>The answer bit that turns the feedback of a tap off.</summary>
    internal const uint TapFeedbackDisabled = 0x00000008;

    /// <summary>The answer bit that turns the visual feedback of touch on.</summary>
    internal const uint TouchUiForceOn = 0x00000100;

    /// <summary>The answer bit that turns the visual feedback of touch off.</summary>
    internal const uint TouchUiForceOff = 0x00000200;

    /// <summary>The answer bit that turns flicks off.</summary>
    internal const uint FlicksDisabled = 0x00010000;

    /// <summary>Builds the answer of the window procedure.</summary>
    /// <param name="options">The features that are on.</param>
    /// <returns>The answer, in the bits that Windows defines for the message.</returns>
    internal static uint ToAnswer(NativeSystemGestureOptions options)
    {
        var answer = 0U;
        if ((options & NativeSystemGestureOptions.PressAndHold) == 0)
        {
            answer |= PressAndHoldDisabled;
        }

        if ((options & NativeSystemGestureOptions.TapFeedback) == 0)
        {
            answer |= TapFeedbackDisabled;
        }

        answer |= (options & NativeSystemGestureOptions.TouchFeedback) != 0 ? TouchUiForceOn : TouchUiForceOff;
        if ((options & NativeSystemGestureOptions.Flicks) == 0)
        {
            answer |= FlicksDisabled;
        }

        return answer;
    }
}
