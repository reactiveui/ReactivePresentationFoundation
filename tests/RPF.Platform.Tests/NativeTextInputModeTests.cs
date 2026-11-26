// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies how the request of a text control is converted to the values of the native input method APIs.</summary>
public sealed class NativeTextInputModeTests
{
    /// <summary>The Windows bits of native, full shape and romaji conversion.</summary>
    private const int NativeFullShapeRoman = 0x1 | 0x8 | 0x10;

    /// <summary>The Windows bits of automatic and conversation sentence modes.</summary>
    private const int AutomaticConversation = 0x4 | 0x10;

    /// <summary>The spellcheck hint.</summary>
    private const uint SpellcheckHint = 2;

    /// <summary>A request that cares about nothing leaves the input method as it is.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DoNotCareLeavesTheInputMethodAsItIs()
    {
        var mode = NativeTextInputMode.From(new(InputMethodState.DoNotCare, ImeConversionModeValues.DoNotCare, ImeSentenceModeValues.DoNotCare, TextInputHints.None));

        await Assert.That(mode.IsUnchanged).IsTrue();
        await Assert.That(mode.Hints).IsEqualTo(0U);
    }

    /// <summary>The state, conversion mode, sentence mode and hints become the values of the native APIs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValuesBecomeNativeValues()
    {
        var on = NativeTextInputMode.From(new(
            InputMethodState.On,
            ImeConversionModeValues.Native | ImeConversionModeValues.FullShape | ImeConversionModeValues.Roman,
            ImeSentenceModeValues.Automatic | ImeSentenceModeValues.Conversation,
            TextInputHints.Spellcheck));
        var off = NativeTextInputMode.From(new(InputMethodState.Off, ImeConversionModeValues.Alphanumeric, ImeSentenceModeValues.None, TextInputHints.None));

        await Assert.That(on.Open).IsEqualTo(1);
        await Assert.That(on.Conversion).IsEqualTo(NativeFullShapeRoman);
        await Assert.That(on.Sentence).IsEqualTo(AutomaticConversation);
        await Assert.That(on.Hints).IsEqualTo(SpellcheckHint);
        await Assert.That(off.Open).IsEqualTo(0);
        await Assert.That(off.Conversion).IsEqualTo(0);
        await Assert.That(off.Sentence).IsEqualTo(0);
    }
}
