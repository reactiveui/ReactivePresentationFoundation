// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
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

    /// <summary>An auto-complete value that the enumeration does not define.</summary>
    private const int UndefinedAutoComplete = 5;

    /// <summary>A new composition keeps its result text apart from the other texts and completes automatically by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionReportsResultTextAndDefaults()
    {
        var composition = new TextComposition(InputManager.Current, null, CommittedText);
        await Assert.That(composition.Text).IsEqualTo(CommittedText);
        await Assert.That(composition.CompositionText).IsEqualTo(string.Empty);
        await Assert.That(composition.ControlText).IsEqualTo(string.Empty);
        await Assert.That(composition.SystemText).IsEqualTo(string.Empty);
        await Assert.That(composition.SystemCompositionText).IsEqualTo(string.Empty);
        await Assert.That(composition.AutoComplete).IsEqualTo(TextCompositionAutoComplete.On);
        var manual = new TextComposition(InputManager.Current, null, CommittedText, TextCompositionAutoComplete.Off);
        await Assert.That(manual.AutoComplete).IsEqualTo(TextCompositionAutoComplete.Off);
    }

    /// <summary>The constructors reject a null result text and an undefined auto-complete value, and the manager rejects null and managerless compositions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionRejectsInvalidArguments()
    {
        await Assert.That(static () => new TextComposition(InputManager.Current, null, null!)).Throws<ArgumentException>();
        await Assert.That(static () => new TextComposition(InputManager.Current, null, CommittedText, (TextCompositionAutoComplete)UndefinedAutoComplete)).Throws<InvalidEnumArgumentException>();
        await Assert.That(static () => TextCompositionManager.StartComposition(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextCompositionManager.UpdateComposition(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => TextCompositionManager.CompleteComposition(null!)).Throws<ArgumentNullException>();
        var withoutManager = new TextComposition(null!, null, CommittedText);
        await Assert.That(() => TextCompositionManager.StartComposition(withoutManager)).Throws<ArgumentException>();
    }

    /// <summary>Completing a started composition raises the text input event with the composition text.</summary>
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
            var composition = new TextComposition(InputManager.Current, border, CommittedText, TextCompositionAutoComplete.Off);
            await Assert.That(TextCompositionManager.StartComposition(composition)).IsFalse();
            await Assert.That(TextCompositionManager.CompleteComposition(composition)).IsFalse();
        }
        finally
        {
            TextCompositionManager.RemoveTextInputHandler(border, handler);
        }

        await Assert.That(texts.Count).IsEqualTo(1);
        await Assert.That(texts[0]).IsEqualTo(CommittedText);
    }

    /// <summary>A handled preview completion cancels the text input of the same composition and reports the input as handled.</summary>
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
            var composition = new TextComposition(InputManager.Current, border, CommittedText, TextCompositionAutoComplete.Off);
            _ = TextCompositionManager.StartComposition(composition);
            await Assert.That(TextCompositionManager.CompleteComposition(composition)).IsTrue();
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
            var composition = new TextComposition(InputManager.Current, border, CommittedText, TextCompositionAutoComplete.Off);
            await Assert.That(TextCompositionManager.StartComposition(composition)).IsFalse();
            await Assert.That(TextCompositionManager.UpdateComposition(composition)).IsFalse();
        }
        finally
        {
            TextCompositionManager.RemoveTextInputStartHandler(border, start);
            TextCompositionManager.RemoveTextInputUpdateHandler(border, update);
        }

        await Assert.That(starts).IsEqualTo(1);
        await Assert.That(updates).IsEqualTo(1);
    }

    /// <summary>Text input data built from a string reports that text, no control or system text, and the keyboard that produced it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextInputDataFromStringCarriesTextAndDevice()
    {
        var args = new TextCompositionEventArgs(TypedText);
        await Assert.That(args.Text).IsEqualTo(TypedText);
        await Assert.That(args.ControlText).IsEqualTo(string.Empty);
        await Assert.That(args.SystemText).IsEqualTo(string.Empty);
        await Assert.That(args.Device).IsSameReferenceAs(Keyboard.PrimaryDevice);
        await Assert.That(args.TextComposition.Text).IsEqualTo(TypedText);
    }
}
