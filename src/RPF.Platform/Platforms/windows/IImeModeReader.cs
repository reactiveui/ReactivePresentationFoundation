// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows;

/// <summary>Reads the open status and the conversion and sentence mode that an IMM32 input context holds.</summary>
internal interface IImeModeReader
{
    /// <summary>Reads the state of the input method.</summary>
    /// <param name="open">Receives one when the input method is open, otherwise zero.</param>
    /// <param name="conversion">Receives the <c>IME_CMODE_</c> bits.</param>
    /// <param name="sentence">Receives the <c>IME_SMODE_</c> bits.</param>
    /// <returns>True when the input context could be read.</returns>
    bool TryRead(out int open, out int conversion, out int sentence);
}
