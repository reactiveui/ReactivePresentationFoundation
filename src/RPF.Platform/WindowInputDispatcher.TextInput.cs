// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Routes the input method notifications of the native window to the focused element.</summary>
internal sealed partial class WindowInputDispatcher
{
    /// <summary>Stores the router that turns preedit and commit notifications into text composition events.</summary>
    private ImeCompositionRouter? _textInputRouter;

    /// <summary>Gets or sets the action that tells the native input method to forget its composition, or null when the platform has none.</summary>
    internal Action? ResetNativeTextInput { get; set; }

    /// <summary>Gets whether a text composition is in progress.</summary>
    internal bool IsComposing => _textInputRouter?.IsComposing ?? false;

    /// <summary>Routes one input method notification to the element that has keyboard focus.</summary>
    /// <param name="input">The notification.</param>
    internal void DispatchTextInput(in NativeTextInputEvent input)
    {
        root.VerifyAccess();
        if (input.Kind == NativeTextInputEventKind.ModeChanged)
        {
            InputMethodServices.ReportState(
                NativeTextInputMode.StateValue(input.Open),
                NativeTextInputMode.ConversionValues(input.Conversion),
                NativeTextInputMode.SentenceValues(input.Sentence));
            return;
        }

        var target = FocusedTarget();
        var router = TextInputRouter();
        if (target is null)
        {
            router.Cancel();
            return;
        }

        if (input.Kind == NativeTextInputEventKind.Preedit)
        {
            router.SetPreedit(target, input.Text, input.Caret, input.Runs);
            return;
        }

        if (input.Kind == NativeTextInputEventKind.Commit)
        {
            router.Commit(target, input.Text);
            return;
        }

        _ = input.Kind == NativeTextInputEventKind.DeleteSurroundingText
            ? router.DeleteSurroundingText(target, input.DeleteBefore, input.DeleteAfter)
            : throw new InvalidOperationException("The native input method notification is unknown.");
    }

    /// <summary>Completes the composition in progress with its preedit text and tells the input method to forget it.</summary>
    internal void ResetTextInput()
    {
        root.VerifyAccess();
        var router = TextInputRouter();
        if (router.IsComposing)
        {
            router.Complete();
            return;
        }

        ResetNativeTextInput?.Invoke();
    }

    /// <summary>Gets the router, creating it when the first notification arrives.</summary>
    /// <returns>The router of this window.</returns>
    private ImeCompositionRouter TextInputRouter() => _textInputRouter ??= new(() => ResetNativeTextInput?.Invoke());
}
