// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies text composition state, the composition start, update and complete routes, and text input event data.</summary>
[NotInParallel]
public sealed class TextCompositionTests
{
    /// <summary>The committed text used by the composition checks.</summary>
    private const string CommittedText = "abc";

    /// <summary>The text used by the event data checks.</summary>
    private const string TypedText = "x";

    /// <summary>A new composition reports its result text on every text property and defaults to no auto-completion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionReportsResultTextAndDefaults()
    {
        var composition = new TextComposition(InputManager.Current, null, CommittedText);
        await Assert.That(composition.Text).IsEqualTo(CommittedText);
        await Assert.That(composition.ControlText).IsEqualTo(CommittedText);
        await Assert.That(composition.SystemText).IsEqualTo(CommittedText);
        await Assert.That(composition.AutoComplete).IsEqualTo(TextCompositionAutoComplete.Off);
        var automatic = new TextComposition(InputManager.Current, null, CommittedText, TextCompositionAutoComplete.On);
        await Assert.That(automatic.AutoComplete).IsEqualTo(TextCompositionAutoComplete.On);
    }

    /// <summary>A composition needs an input manager and a non-null composition for its events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionRequiresNonNullArguments()
    {
        await Assert.That(static () => new TextComposition(null!, null, CommittedText)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextCompositionManager.StartComposition(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextCompositionManager.CompleteComposition(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Completing a composition raises the text input event with the composition text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletedCompositionRaisesTextInput()
    {
        var border = new Border();
        var texts = new List<string>();
        TextCompositionEventHandler handler = (_, e) => texts.Add(e.Text);
        TextCompositionManager.AddTextInputHandler(border, handler);
        try
        {
            var completed = TextCompositionManager.CompleteComposition(new(InputManager.Current, border, CommittedText));
            await Assert.That(completed).IsTrue();
        }
        finally
        {
            TextCompositionManager.RemoveTextInputHandler(border, handler);
        }

        await Assert.That(texts.Count).IsEqualTo(1);
        await Assert.That(texts[0]).IsEqualTo(CommittedText);
    }

    /// <summary>A handled preview completion cancels the text input of the same composition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledPreviewCancelsCompletion()
    {
        var border = new Border();
        var inputs = 0;
        TextCompositionEventHandler preview = static (_, e) => e.Handled = true;
        TextCompositionEventHandler input = (_, _) => inputs++;
        TextCompositionManager.AddPreviewTextInputHandler(border, preview);
        TextCompositionManager.AddTextInputHandler(border, input);
        try
        {
            var completed = TextCompositionManager.CompleteComposition(new(InputManager.Current, border, CommittedText));
            await Assert.That(completed).IsFalse();
        }
        finally
        {
            TextCompositionManager.RemovePreviewTextInputHandler(border, preview);
            TextCompositionManager.RemoveTextInputHandler(border, input);
        }

        await Assert.That(inputs).IsEqualTo(0);
    }

    /// <summary>Starting and updating a composition raise their start and update events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StartAndUpdateRaiseTheirEvents()
    {
        var border = new Border();
        var starts = 0;
        var updates = 0;
        TextCompositionEventHandler start = (_, _) => starts++;
        TextCompositionEventHandler update = (_, _) => updates++;
        TextCompositionManager.AddTextInputStartHandler(border, start);
        TextCompositionManager.AddTextInputUpdateHandler(border, update);
        try
        {
            var composition = new TextComposition(InputManager.Current, border, CommittedText);
            await Assert.That(TextCompositionManager.StartComposition(composition)).IsTrue();
            await Assert.That(TextCompositionManager.UpdateComposition(composition)).IsTrue();
        }
        finally
        {
            TextCompositionManager.RemoveTextInputStartHandler(border, start);
            TextCompositionManager.RemoveTextInputUpdateHandler(border, update);
        }

        await Assert.That(starts).IsEqualTo(1);
        await Assert.That(updates).IsEqualTo(1);
    }

    /// <summary>Text input data built from a string reports that text and the keyboard that produced it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextInputDataFromStringCarriesTextAndDevice()
    {
        var args = new TextCompositionEventArgs(TypedText);
        await Assert.That(args.Text).IsEqualTo(TypedText);
        await Assert.That(args.ControlText).IsEqualTo(TypedText);
        await Assert.That(args.SystemText).IsEqualTo(TypedText);
        await Assert.That(args.Device).IsSameReferenceAs(Keyboard.PrimaryDevice);
        await Assert.That(args.TextComposition.Text).IsEqualTo(TypedText);
    }
}
