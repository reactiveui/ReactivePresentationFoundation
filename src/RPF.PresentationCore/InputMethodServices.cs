// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation;

/// <summary>Connects the <see cref="InputMethod"/> of the calling thread to the native input method of the platform. RPF addition.</summary>
public static class InputMethodServices
{
    /// <summary>Registers the service that shows the dialogs of the native input method for the <see cref="InputMethod"/> of the calling thread.</summary>
    /// <param name="service">The service, or null to remove it.</param>
    public static void Register(IInputMethodService? service) => InputMethod.Current.Service = service;

    /// <summary>Applies a state that the user changed in the native input method to the <see cref="InputMethod"/> of the calling thread.</summary>
    /// <param name="state">Whether the input method is open, or <see cref="InputMethodState.DoNotCare"/> to leave it.</param>
    /// <param name="conversionMode">The conversion mode, or <see cref="ImeConversionModeValues.DoNotCare"/> to leave it.</param>
    /// <param name="sentenceMode">The sentence mode, or <see cref="ImeSentenceModeValues.DoNotCare"/> to leave it.</param>
    public static void ReportState(InputMethodState state, ImeConversionModeValues conversionMode, ImeSentenceModeValues sentenceMode)
    {
        var current = InputMethod.Current;
        InputMethod.IsReportingNativeState = true;
        try
        {
            if (state != InputMethodState.DoNotCare)
            {
                current.ImeState = state;
            }

            if (conversionMode != ImeConversionModeValues.DoNotCare)
            {
                current.ImeConversionMode = conversionMode;
            }

            if (sentenceMode != ImeSentenceModeValues.DoNotCare)
            {
                current.ImeSentenceMode = sentenceMode;
            }
        }
        finally
        {
            InputMethod.IsReportingNativeState = false;
        }
    }
}
