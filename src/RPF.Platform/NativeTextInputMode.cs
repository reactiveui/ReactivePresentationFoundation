// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Describes what the focused control asks of the native input method, in the values of the native input method APIs.</summary>
/// <param name="Open">Whether the input method is open: one for open, zero for closed, or -1 to leave it as it is.</param>
/// <param name="Conversion">The conversion mode as <c>IME_CMODE_*</c> bits, or -1 to leave it as it is.</param>
/// <param name="Sentence">The sentence mode as <c>IME_SMODE_*</c> bits, or -1 to leave it as it is.</param>
/// <param name="Hints">The content hints, which have the values of the content hints of <c>zwp_text_input_v3</c>.</param>
internal readonly record struct NativeTextInputMode(int Open, int Conversion, int Sentence, uint Hints)
{
    /// <summary>The value that leaves a part of the input method as it is.</summary>
    internal const int Unchanged = -1;

    /// <summary>The Windows conversion bit for the native (not alphanumeric) mode, IME_CMODE_NATIVE.</summary>
    private const int ConversionNative = 0x1;

    /// <summary>The Windows conversion bit for Katakana, IME_CMODE_KATAKANA.</summary>
    private const int ConversionKatakana = 0x2;

    /// <summary>The Windows conversion bit for full shape, IME_CMODE_FULLSHAPE.</summary>
    private const int ConversionFullShape = 0x8;

    /// <summary>The Windows conversion bit for romaji input, IME_CMODE_ROMAN.</summary>
    private const int ConversionRoman = 0x10;

    /// <summary>The Windows conversion bit for character code input, IME_CMODE_CHARCODE.</summary>
    private const int ConversionCharCode = 0x20;

    /// <summary>The Windows conversion bit for no conversion, IME_CMODE_NOCONVERSION.</summary>
    private const int ConversionNoConversion = 0x100;

    /// <summary>The Windows conversion bit for end user defined characters, IME_CMODE_EUDC.</summary>
    private const int ConversionEudc = 0x200;

    /// <summary>The Windows conversion bit for symbol input, IME_CMODE_SYMBOL.</summary>
    private const int ConversionSymbol = 0x400;

    /// <summary>The Windows conversion bit for the fixed mode, IME_CMODE_FIXED.</summary>
    private const int ConversionFixed = 0x800;

    /// <summary>The Windows sentence bit for plural clause conversion, IME_SMODE_PLAURALCLAUSE.</summary>
    private const int SentencePluralClause = 0x1;

    /// <summary>The Windows sentence bit for single conversion, IME_SMODE_SINGLECONVERT.</summary>
    private const int SentenceSingleConvert = 0x2;

    /// <summary>The Windows sentence bit for automatic conversion, IME_SMODE_AUTOMATIC.</summary>
    private const int SentenceAutomatic = 0x4;

    /// <summary>The Windows sentence bit for phrase prediction, IME_SMODE_PHRASEPREDICT.</summary>
    private const int SentencePhrasePredict = 0x8;

    /// <summary>The Windows sentence bit for conversation, IME_SMODE_CONVERSATION.</summary>
    private const int SentenceConversation = 0x10;

    /// <summary>Gets a value indicating whether the mode asks for no change of the state of the input method.</summary>
    internal bool IsUnchanged => Open == Unchanged && Conversion == Unchanged && Sentence == Unchanged;

    /// <summary>Converts the request of a control to the values of the native APIs.</summary>
    /// <param name="mode">The request.</param>
    /// <returns>The values.</returns>
    internal static NativeTextInputMode From(TextInputMode mode) => new(
        mode.State switch
        {
            InputMethodState.On => 1,
            InputMethodState.Off => 0,
            _ => Unchanged,
        },
        mode.ConversionMode == ImeConversionModeValues.DoNotCare ? Unchanged : ConversionBits(mode.ConversionMode),
        mode.SentenceMode == ImeSentenceModeValues.DoNotCare ? Unchanged : SentenceBits(mode.SentenceMode),
        (uint)mode.Hints);

    /// <summary>Converts a conversion mode of WPF to the <c>IME_CMODE_*</c> bits.</summary>
    /// <param name="mode">The conversion mode, which is not DoNotCare.</param>
    /// <returns>The bits. The alphanumeric mode is the absence of the native bit.</returns>
    internal static int ConversionBits(ImeConversionModeValues mode)
    {
        var bits = 0;
        bits |= (mode & ImeConversionModeValues.Native) != 0 ? ConversionNative : 0;
        bits |= (mode & ImeConversionModeValues.Katakana) != 0 ? ConversionKatakana : 0;
        bits |= (mode & ImeConversionModeValues.FullShape) != 0 ? ConversionFullShape : 0;
        bits |= (mode & ImeConversionModeValues.Roman) != 0 ? ConversionRoman : 0;
        bits |= (mode & ImeConversionModeValues.CharCode) != 0 ? ConversionCharCode : 0;
        bits |= (mode & ImeConversionModeValues.NoConversion) != 0 ? ConversionNoConversion : 0;
        bits |= (mode & ImeConversionModeValues.Eudc) != 0 ? ConversionEudc : 0;
        bits |= (mode & ImeConversionModeValues.Symbol) != 0 ? ConversionSymbol : 0;
        bits |= (mode & ImeConversionModeValues.Fixed) != 0 ? ConversionFixed : 0;
        return bits;
    }

    /// <summary>Converts a sentence mode of WPF to the <c>IME_SMODE_*</c> bits.</summary>
    /// <param name="mode">The sentence mode, which is not DoNotCare.</param>
    /// <returns>The bits.</returns>
    internal static int SentenceBits(ImeSentenceModeValues mode)
    {
        var bits = 0;
        bits |= (mode & ImeSentenceModeValues.PluralClause) != 0 ? SentencePluralClause : 0;
        bits |= (mode & ImeSentenceModeValues.SingleConversion) != 0 ? SentenceSingleConvert : 0;
        bits |= (mode & ImeSentenceModeValues.Automatic) != 0 ? SentenceAutomatic : 0;
        bits |= (mode & ImeSentenceModeValues.PhrasePrediction) != 0 ? SentencePhrasePredict : 0;
        bits |= (mode & ImeSentenceModeValues.Conversation) != 0 ? SentenceConversation : 0;
        return bits;
    }
}
