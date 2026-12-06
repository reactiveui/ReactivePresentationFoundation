// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies that a state change that the native input method reports updates <see cref="InputMethod"/> and raises its events.</summary>
[NotInParallel]
public sealed class WindowInputDispatcherImeStateTests
{
    /// <summary>The Windows bits of native and full shape conversion.</summary>
    private const int NativeFullShape = 0x1 | 0x8;

    /// <summary>The Windows bit of the automatic sentence mode.</summary>
    private const int Automatic = 0x4;

    /// <summary>Opening the input method sets the state and raises <see cref="InputMethod.StateChanged"/> once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenStatusSetsTheStateAndRaisesTheEvent()
    {
        var method = InputMethod.Current;
        var previous = method.ImeState;
        var raised = 0;
        InputMethodStateChangedEventHandler handler = (_, _) => raised++;

        method.ImeState = InputMethodState.Off;
        method.StateChanged += handler;
        try
        {
            new WindowInputDispatcher(new Grid()).DispatchTextInput(NativeTextInputEvent.ModeChanged(1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));

            await Assert.That(method.ImeState).IsEqualTo(InputMethodState.On);
            await Assert.That(raised).IsEqualTo(1);
        }
        finally
        {
            method.StateChanged -= handler;
            method.ImeState = previous;
        }
    }

    /// <summary>The conversion and sentence modes are read back as the WPF values; unchanged parts leave the other values alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionAndSentenceModesAreReadBack()
    {
        var method = InputMethod.Current;
        var state = method.ImeState;
        var conversion = method.ImeConversionMode;
        var sentence = method.ImeSentenceMode;
        method.ImeState = InputMethodState.On;
        try
        {
            var input = new WindowInputDispatcher(new Grid());
            input.DispatchTextInput(NativeTextInputEvent.ModeChanged(NativeTextInputMode.Unchanged, NativeFullShape, NativeTextInputMode.Unchanged));
            input.DispatchTextInput(NativeTextInputEvent.ModeChanged(NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged, Automatic));

            await Assert.That(method.ImeConversionMode).IsEqualTo(ImeConversionModeValues.Native | ImeConversionModeValues.FullShape);
            await Assert.That(method.ImeSentenceMode).IsEqualTo(ImeSentenceModeValues.Automatic);
            await Assert.That(method.ImeState).IsEqualTo(InputMethodState.On);
        }
        finally
        {
            method.ImeState = state;
            method.ImeConversionMode = conversion;
            method.ImeSentenceMode = sentence;
        }
    }

    /// <summary>A state change does not count as the composition of the focused element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StateChangeLeavesTheCompositionAlone()
    {
        var input = new WindowInputDispatcher(new Grid());
        input.DispatchTextInput(NativeTextInputEvent.ModeChanged(1, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));

        await Assert.That(input.IsComposing).IsFalse();
    }
}
