// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/InputMethod.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Turns the <c>WM_IME_NOTIFY</c> messages that report a change of the state of the input method into notifications of the host, without calling the operating system.</summary>
internal static class ImeModeNotification
{
    /// <summary>Decodes one notification of the input method.</summary>
    /// <param name="command">The <c>IMN_</c> command, which is the first parameter of the message.</param>
    /// <param name="reader">The reader of the input context.</param>
    /// <param name="input">Receives the notification when the command reports a change of state.</param>
    /// <returns>True when the command reports the open status, the conversion mode or the sentence mode and the input context could be read.</returns>
    internal static bool TryDecode(uint command, IImeModeReader reader, out NativeTextInputEvent input)
    {
        input = default;
        if (command is not (Imm32.ImnSetOpenStatus or Imm32.ImnSetConversionMode or Imm32.ImnSetSentenceMode))
        {
            return false;
        }

        if (!reader.TryRead(out var open, out var conversion, out var sentence))
        {
            return false;
        }

        input = command switch
        {
            Imm32.ImnSetOpenStatus => NativeTextInputEvent.ModeChanged(open, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged),
            Imm32.ImnSetConversionMode => NativeTextInputEvent.ModeChanged(NativeTextInputMode.Unchanged, conversion, NativeTextInputMode.Unchanged),
            _ => NativeTextInputEvent.ModeChanged(NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged, sentence),
        };
        return true;
    }
}
