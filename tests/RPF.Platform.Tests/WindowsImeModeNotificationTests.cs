// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the <c>WM_IME_NOTIFY</c> commands that report the state of the input method decode into notifications, and that the native bits map to the WPF values.</summary>
public sealed class WindowsImeModeNotificationTests
{
    /// <summary>The Windows bits of native and full shape conversion.</summary>
    private const int NativeFullShape = 0x1 | 0x8;

    /// <summary>The Windows bit of the Katakana conversion.</summary>
    private const int KatakanaBit = 0x2;

    /// <summary>The Windows bits of automatic and conversation sentence modes.</summary>
    private const int AutomaticConversation = 0x4 | 0x10;

    /// <summary>A command that is none of the three state commands.</summary>
    private const uint OtherCommand = 2;

    /// <summary>Changing the open status reports only the open status.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenStatusReportsOnlyTheOpenStatus()
    {
        var found = ImeModeNotification.TryDecode(Imm32.ImnSetOpenStatus, new FakeModeReader(1, NativeFullShape, 0), out var input);

        await Assert.That(found).IsTrue();
        await Assert.That(input.Kind).IsEqualTo(NativeTextInputEventKind.ModeChanged);
        await Assert.That(input.Open).IsEqualTo(1);
        await Assert.That(input.Conversion).IsEqualTo(NativeTextInputMode.Unchanged);
        await Assert.That(input.Sentence).IsEqualTo(NativeTextInputMode.Unchanged);
    }

    /// <summary>Changing the conversion mode reports only the conversion bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionModeReportsOnlyTheConversion()
    {
        var found = ImeModeNotification.TryDecode(Imm32.ImnSetConversionMode, new FakeModeReader(1, NativeFullShape, 0), out var input);

        await Assert.That(found).IsTrue();
        await Assert.That(input.Open).IsEqualTo(NativeTextInputMode.Unchanged);
        await Assert.That(input.Conversion).IsEqualTo(NativeFullShape);
        await Assert.That(input.Sentence).IsEqualTo(NativeTextInputMode.Unchanged);
    }

    /// <summary>Changing the sentence mode reports only the sentence bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SentenceModeReportsOnlyTheSentence()
    {
        var found = ImeModeNotification.TryDecode(Imm32.ImnSetSentenceMode, new FakeModeReader(1, 0, AutomaticConversation), out var input);

        await Assert.That(found).IsTrue();
        await Assert.That(input.Open).IsEqualTo(NativeTextInputMode.Unchanged);
        await Assert.That(input.Conversion).IsEqualTo(NativeTextInputMode.Unchanged);
        await Assert.That(input.Sentence).IsEqualTo(AutomaticConversation);
    }

    /// <summary>Other commands and an unreadable input context report nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherCommandsAndUnreadableContextsReportNothing()
    {
        var other = ImeModeNotification.TryDecode(OtherCommand, new FakeModeReader(1, 0, 0), out _);
        var unreadable = ImeModeNotification.TryDecode(Imm32.ImnSetOpenStatus, new FakeModeReader(1, 0, 0) { Readable = false }, out _);

        await Assert.That(other).IsFalse();
        await Assert.That(unreadable).IsFalse();
    }

    /// <summary>The open status maps to On and Off, and the unchanged marker to DoNotCare.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenStatusMapsToTheInputMethodState()
    {
        await Assert.That(NativeTextInputMode.StateValue(1)).IsEqualTo(InputMethodState.On);
        await Assert.That(NativeTextInputMode.StateValue(0)).IsEqualTo(InputMethodState.Off);
        await Assert.That(NativeTextInputMode.StateValue(NativeTextInputMode.Unchanged)).IsEqualTo(InputMethodState.DoNotCare);
    }

    /// <summary>The conversion bits map to the WPF values, with Alphanumeric when neither Native nor Katakana is set, and map back to the same bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionBitsMapToWpfValuesAndBack()
    {
        var native = NativeTextInputMode.ConversionValues(NativeFullShape);
        var alphanumeric = NativeTextInputMode.ConversionValues(0);
        var katakana = NativeTextInputMode.ConversionValues(KatakanaBit);

        await Assert.That(native).IsEqualTo(ImeConversionModeValues.Native | ImeConversionModeValues.FullShape);
        await Assert.That(alphanumeric).IsEqualTo(ImeConversionModeValues.Alphanumeric);
        await Assert.That(katakana).IsEqualTo(ImeConversionModeValues.Katakana);
        await Assert.That(NativeTextInputMode.ConversionBits(native)).IsEqualTo(NativeFullShape);
        await Assert.That(NativeTextInputMode.ConversionValues(NativeTextInputMode.Unchanged)).IsEqualTo(ImeConversionModeValues.DoNotCare);
    }

    /// <summary>The sentence bits map to the WPF values, with None when no bit is set, and map back to the same bits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SentenceBitsMapToWpfValuesAndBack()
    {
        var mode = NativeTextInputMode.SentenceValues(AutomaticConversation);

        await Assert.That(mode).IsEqualTo(ImeSentenceModeValues.Automatic | ImeSentenceModeValues.Conversation);
        await Assert.That(NativeTextInputMode.SentenceValues(0)).IsEqualTo(ImeSentenceModeValues.None);
        await Assert.That(NativeTextInputMode.SentenceBits(mode)).IsEqualTo(AutomaticConversation);
        await Assert.That(NativeTextInputMode.SentenceValues(NativeTextInputMode.Unchanged)).IsEqualTo(ImeSentenceModeValues.DoNotCare);
    }

    /// <summary>Plays back one state of the input context.</summary>
    /// <param name="openValue">The open status.</param>
    /// <param name="conversionValue">The conversion bits.</param>
    /// <param name="sentenceValue">The sentence bits.</param>
    private sealed class FakeModeReader(int openValue, int conversionValue, int sentenceValue) : IImeModeReader
    {
        /// <summary>Gets or sets a value indicating whether the input context can be read.</summary>
        public bool Readable { get; set; } = true;

        /// <inheritdoc />
        public bool TryRead(out int open, out int conversion, out int sentence)
        {
            open = openValue;
            conversion = conversionValue;
            sentence = sentenceValue;
            return Readable;
        }
    }
}
