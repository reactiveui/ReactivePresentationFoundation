// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ImmComposition.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Turns the IMM32 composition messages of a window into the input method notifications of the host, without calling the operating system.</summary>
internal sealed class ImeCompositionDecoder
{
    /// <summary>Stores the notifications that were decoded and not yet dequeued.</summary>
    private readonly Queue<NativeTextInputEvent> _events = new();

    /// <summary>Stores whether a preedit text was sent that no result or cancellation ended.</summary>
    private bool _preeditShown;

    /// <summary>Gets whether the input method started a composition that it has not ended.</summary>
    internal bool IsComposing { get; private set; }

    /// <summary>Takes the oldest decoded notification.</summary>
    /// <param name="input">The notification.</param>
    /// <returns>True when a notification was waiting.</returns>
    internal bool TryDequeue(out NativeTextInputEvent input) => _events.TryDequeue(out input);

    /// <summary>Queues a notification that does not come from a composition message, such as a change of the state of the input method.</summary>
    /// <param name="input">The notification.</param>
    internal void Enqueue(in NativeTextInputEvent input) => _events.Enqueue(input);

    /// <summary>Forgets the preedit text that is outstanding, after the host cancelled the composition itself.</summary>
    internal void Reset() => _preeditShown = false;

    /// <summary>Decodes one input method message.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="flags">The long parameter of the message, which holds the GCS_ flags of a composition message.</param>
    /// <param name="reader">The reader of the input context.</param>
    /// <returns>True when the message is an input method composition message that the host handled, so that the default procedure must not see it.</returns>
    internal bool Handle(uint message, nint flags, IImeContextReader reader)
    {
        if (message == Imm32.WmImeStartComposition)
        {
            IsComposing = true;
            return true;
        }

        if (message == Imm32.WmImeEndComposition)
        {
            IsComposing = false;
            EndPreedit();
            return true;
        }

        if (message != Imm32.WmImeComposition)
        {
            return false;
        }

        Decode((uint)flags, reader);
        return true;
    }

    /// <summary>Maps an IMM32 clause attribute to the style of the host.</summary>
    /// <param name="attribute">The ATTR_ value.</param>
    /// <returns>The style.</returns>
    private static ImePreeditStyle StyleOf(byte attribute) => attribute switch
    {
        Imm32.AttrTargetConverted => ImePreeditStyle.TargetConverted,
        Imm32.AttrConverted => ImePreeditStyle.Converted,
        Imm32.AttrFixedConverted => ImePreeditStyle.FixedConverted,
        Imm32.AttrTargetNotConverted => ImePreeditStyle.TargetNotConverted,
        Imm32.AttrInputError => ImePreeditStyle.InputError,
        _ => ImePreeditStyle.Input,
    };

    /// <summary>Groups the attributes of the characters into clauses of one style.</summary>
    /// <param name="attributes">The attribute of each UTF-16 code unit.</param>
    /// <param name="length">The length of the composition string.</param>
    /// <returns>The clauses, or null when the input method gave no attributes.</returns>
    private static List<ImePreeditRun>? RunsOf(byte[] attributes, int length)
    {
        var count = Math.Min(attributes.Length, length);
        if (count == 0)
        {
            return null;
        }

        List<ImePreeditRun> runs = [];
        var start = 0;
        for (var index = 1; index <= count; index++)
        {
            if (index < count && attributes[index] == attributes[start])
            {
                continue;
            }

            runs.Add(new(start, index - start, StyleOf(attributes[start])));
            start = index;
        }

        return runs;
    }

    /// <summary>Picks the caret of the preedit text as the editor of WPF does: the cursor of the input method counts only next to text that is being typed.</summary>
    /// <param name="cursor">The cursor position that the input method reports.</param>
    /// <param name="attributes">The attribute of each UTF-16 code unit.</param>
    /// <returns>The caret index, or -1 to put the caret at the end.</returns>
    private static int CaretOf(int cursor, byte[] attributes)
    {
        var nextIsInput = cursor >= 0 && cursor < attributes.Length && attributes[cursor] == Imm32.AttrInput;
        var previousIsInput = cursor > 0 && cursor - 1 < attributes.Length && attributes[cursor - 1] == Imm32.AttrInput;
        return nextIsInput || previousIsInput ? cursor : -1;
    }

    /// <summary>Decodes a composition message: the result string first, then the new composition string, as the editor of WPF handles them.</summary>
    /// <param name="flags">The GCS_ flags.</param>
    /// <param name="reader">The reader of the input context.</param>
    private void Decode(uint flags, IImeContextReader reader)
    {
        if ((flags & Imm32.GcsResultStr) != 0)
        {
            DecodeResult(reader.ReadString(Imm32.GcsResultStr));
        }

        if ((flags & Imm32.GcsCompStr) != 0)
        {
            DecodePreedit(flags, reader);
            return;
        }

        if (flags != 0)
        {
            return;
        }

        EndPreedit();
    }

    /// <summary>Queues the committed text.</summary>
    /// <param name="result">The result string.</param>
    private void DecodeResult(string result)
    {
        _preeditShown = false;
        if (result.Length == 0)
        {
            return;
        }

        _events.Enqueue(NativeTextInputEvent.Commit(result));
    }

    /// <summary>Queues the new composition string with its caret and clauses.</summary>
    /// <param name="flags">The GCS_ flags.</param>
    /// <param name="reader">The reader of the input context.</param>
    private void DecodePreedit(uint flags, IImeContextReader reader)
    {
        var text = reader.ReadString(Imm32.GcsCompStr);
        if (text.Length == 0)
        {
            EndPreedit();
            return;
        }

        var attributes = (flags & Imm32.GcsCompAttr) != 0 ? reader.ReadAttributes() : [];
        var cursor = (flags & Imm32.GcsCursorPos) != 0 ? reader.ReadCursor() : -1;
        _preeditShown = true;
        _events.Enqueue(NativeTextInputEvent.Preedit(text, CaretOf(cursor, attributes), RunsOf(attributes, text.Length)));
    }

    /// <summary>Queues an empty preedit text when a preedit text is outstanding, which ends the composition without a result.</summary>
    private void EndPreedit()
    {
        if (!_preeditShown)
        {
            return;
        }

        _preeditShown = false;
        _events.Enqueue(NativeTextInputEvent.Preedit(string.Empty));
    }
}
