// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the order of the composition events, the stage rules and the texts that each event reports, as WPF raises them.</summary>
[NotInParallel]
public sealed class TextCompositionEventOrderTests
{
    /// <summary>The name that the log uses for the tunneling composition start event.</summary>
    private const string PreviewStart = "PreviewTextInputStart";

    /// <summary>The name that the log uses for the bubbling composition start event.</summary>
    private const string Start = "TextInputStart";

    /// <summary>The name that the log uses for the tunneling composition update event.</summary>
    private const string PreviewUpdate = "PreviewTextInputUpdate";

    /// <summary>The name that the log uses for the bubbling composition update event.</summary>
    private const string Update = "TextInputUpdate";

    /// <summary>The name that the log uses for the tunneling text input event.</summary>
    private const string PreviewInput = "PreviewTextInput";

    /// <summary>The name that the log uses for the bubbling text input event.</summary>
    private const string Input = "TextInput";

    /// <summary>The composition text that the update checks use.</summary>
    private const string Preedit = "ni";

    /// <summary>The result text that the completion checks use.</summary>
    private const string Result = "ni3";

    /// <summary>A manual composition raises start, update and completion events in the WPF order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManualCompositionRaisesEventsInWpfOrder()
    {
        var border = new Border();
        var log = new List<string>();
        using var subscription = Subscribe(border, log);
        var composition = new TextComposition(InputManager.Current, border, string.Empty, TextCompositionAutoComplete.Off);

        _ = TextCompositionManager.StartComposition(composition);
        _ = TextCompositionManager.UpdateComposition(composition);
        _ = TextCompositionManager.UpdateComposition(composition);
        composition.Complete();

        await Assert.That(string.Join(",", log)).IsEqualTo(string.Join(",", PreviewStart, Start, PreviewUpdate, Update, PreviewUpdate, Update, PreviewInput, Input));
    }

    /// <summary>A completion without updates raises only the start and text input events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionWithoutUpdatesSkipsUpdateEvents()
    {
        var border = new Border();
        var log = new List<string>();
        using var subscription = Subscribe(border, log);
        var composition = new TextComposition(InputManager.Current, border, Result, TextCompositionAutoComplete.Off);

        _ = TextCompositionManager.StartComposition(composition);
        _ = TextCompositionManager.CompleteComposition(composition);

        await Assert.That(string.Join(",", log)).IsEqualTo(string.Join(",", PreviewStart, Start, PreviewInput, Input));
    }

    /// <summary>An automatic composition completes right after its start event has been processed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticCompositionCompletesAfterTheStartEvent()
    {
        var border = new Border();
        var log = new List<string>();
        using var subscription = Subscribe(border, log);
        var composition = new TextComposition(InputManager.Current, border, Result);

        var handled = TextCompositionManager.StartComposition(composition);

        await Assert.That(string.Join(",", log)).IsEqualTo(string.Join(",", PreviewStart, Start, PreviewInput, Input));
        await Assert.That(handled).IsFalse();
        await Assert.That(() => TextCompositionManager.CompleteComposition(composition)).Throws<ArgumentException>();
    }

    /// <summary>A handled preview start event stops the start and the automatic completion and is reported as handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledPreviewStartStopsTheComposition()
    {
        var border = new Border();
        var log = new List<string>();
        using var subscription = Subscribe(border, log);
        TextCompositionEventHandler handle = static (_, e) => e.Handled = true;
        TextCompositionManager.AddPreviewTextInputStartHandler(border, handle);
        var composition = new TextComposition(InputManager.Current, border, Result);

        var handled = TextCompositionManager.StartComposition(composition);
        TextCompositionManager.RemovePreviewTextInputStartHandler(border, handle);

        await Assert.That(handled).IsTrue();
        await Assert.That(string.Join(",", log)).IsEqualTo(PreviewStart);
    }

    /// <summary>A handled start event keeps an automatic composition from completing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledStartEventSkipsAutomaticCompletion()
    {
        var border = new Border();
        var log = new List<string>();
        using var subscription = Subscribe(border, log);
        TextCompositionEventHandler handle = static (_, e) => e.Handled = true;
        TextCompositionManager.AddTextInputStartHandler(border, handle);
        var composition = new TextComposition(InputManager.Current, border, Result);

        var handled = TextCompositionManager.StartComposition(composition);
        TextCompositionManager.RemoveTextInputStartHandler(border, handle);

        await Assert.That(handled).IsTrue();
        await Assert.That(string.Join(",", log)).IsEqualTo(string.Join(",", PreviewStart, Start));
    }

    /// <summary>A handled preview update event skips the update event and a handled preview text input event skips the text input event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledPreviewEventsSkipTheirBubblingEvents()
    {
        var border = new Border();
        var log = new List<string>();
        using var subscription = Subscribe(border, log);
        TextCompositionEventHandler handle = static (_, e) => e.Handled = true;
        TextCompositionManager.AddPreviewTextInputUpdateHandler(border, handle);
        TextCompositionManager.AddPreviewTextInputHandler(border, handle);
        var composition = new TextComposition(InputManager.Current, border, Result, TextCompositionAutoComplete.Off);

        _ = TextCompositionManager.StartComposition(composition);
        var updateHandled = TextCompositionManager.UpdateComposition(composition);
        var completeHandled = TextCompositionManager.CompleteComposition(composition);
        TextCompositionManager.RemovePreviewTextInputUpdateHandler(border, handle);
        TextCompositionManager.RemovePreviewTextInputHandler(border, handle);

        await Assert.That(updateHandled && completeHandled).IsTrue();
        await Assert.That(string.Join(",", log)).IsEqualTo(string.Join(",", PreviewStart, Start, PreviewUpdate, PreviewInput));
    }

    /// <summary>Starting a composition twice, or updating or completing one that has not started or has finished, throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StageRulesRejectMisuse()
    {
        var border = new Border();
        var composition = new TextComposition(InputManager.Current, border, Result, TextCompositionAutoComplete.Off);

        await Assert.That(() => TextCompositionManager.UpdateComposition(composition)).Throws<ArgumentException>();
        await Assert.That(() => TextCompositionManager.CompleteComposition(composition)).Throws<ArgumentException>();
        _ = TextCompositionManager.StartComposition(composition);
        await Assert.That(() => TextCompositionManager.StartComposition(composition)).Throws<ArgumentException>();
        composition.Complete();
        await Assert.That(() => TextCompositionManager.UpdateComposition(composition)).Throws<ArgumentException>();
        await Assert.That(() => TextCompositionManager.CompleteComposition(composition)).Throws<ArgumentException>();
        await Assert.That(() => composition.Complete()).Throws<ArgumentException>();
    }

    /// <summary>The events carry the composition, its source and the texts it holds at the time of each step.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsReportTheTextsOfEachStep()
    {
        var border = new Border();
        var seen = new List<string>();
        TextCompositionEventHandler record = (sender, e) => seen.Add($"{e.RoutedEvent.Name}|{e.TextComposition.CompositionText}|{e.Text}|{ReferenceEquals(e.OriginalSource, border)}");
        TextCompositionManager.AddTextInputUpdateHandler(border, record);
        TextCompositionManager.AddTextInputHandler(border, record);
        var composition = new SettableComposition(border);

        _ = TextCompositionManager.StartComposition(composition);
        composition.Set(Preedit, string.Empty);
        _ = TextCompositionManager.UpdateComposition(composition);
        composition.Set(string.Empty, Result);
        composition.Complete();
        TextCompositionManager.RemoveTextInputUpdateHandler(border, record);
        TextCompositionManager.RemoveTextInputHandler(border, record);

        await Assert.That(string.Join(";", seen)).IsEqualTo($"{Update}|{Preedit}||True;{Input}||{Result}|True");
    }

    /// <summary>Subscribes the log to all six composition events of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="log">The list that receives the event names.</param>
    /// <returns>The scope that removes the handlers.</returns>
    private static Subscription Subscribe(Border element, List<string> log)
    {
        return new(element, log);
    }

    /// <summary>Marks the texts of a composition as WPF's protected setters do for a subclass.</summary>
    /// <param name="source">The element that receives the composition.</param>
    private sealed class SettableComposition(IInputElement source)
        : TextComposition(InputManager.Current, source, string.Empty, TextCompositionAutoComplete.Off)
    {
        /// <summary>Sets the composition and result text.</summary>
        /// <param name="composition">The composition text.</param>
        /// <param name="result">The result text.</param>
        public void Set(string composition, string result)
        {
            CompositionText = composition;
            Text = result;
        }
    }

    /// <summary>Holds the handlers that log the composition events of an element until it is disposed.</summary>
    private sealed class Subscription : IDisposable
    {
        /// <summary>The observed element.</summary>
        private readonly Border _element;

        /// <summary>The handler that records the name of each event.</summary>
        private readonly TextCompositionEventHandler _handler;

        /// <summary>Initializes a new instance of the <see cref="Subscription"/> class.</summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="log">The list that receives the event names.</param>
        public Subscription(Border element, List<string> log)
        {
            _element = element;
            _handler = (_, e) => log.Add(e.RoutedEvent.Name);
            TextCompositionManager.AddPreviewTextInputStartHandler(element, _handler);
            TextCompositionManager.AddTextInputStartHandler(element, _handler);
            TextCompositionManager.AddPreviewTextInputUpdateHandler(element, _handler);
            TextCompositionManager.AddTextInputUpdateHandler(element, _handler);
            TextCompositionManager.AddPreviewTextInputHandler(element, _handler);
            TextCompositionManager.AddTextInputHandler(element, _handler);
        }

        /// <summary>Removes the handlers.</summary>
        public void Dispose()
        {
            TextCompositionManager.RemovePreviewTextInputStartHandler(_element, _handler);
            TextCompositionManager.RemoveTextInputStartHandler(_element, _handler);
            TextCompositionManager.RemovePreviewTextInputUpdateHandler(_element, _handler);
            TextCompositionManager.RemoveTextInputUpdateHandler(_element, _handler);
            TextCompositionManager.RemovePreviewTextInputHandler(_element, _handler);
            TextCompositionManager.RemoveTextInputHandler(_element, _handler);
        }
    }
}
