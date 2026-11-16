// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that preedit and commit notifications of an input method become the composition events of WPF.</summary>
[NotInParallel]
public sealed class ImeCompositionRouterTests
{
    /// <summary>The first preedit text.</summary>
    private const string FirstPreedit = "ni";

    /// <summary>The second preedit text.</summary>
    private const string SecondPreedit = "nihao";

    /// <summary>The committed text.</summary>
    private const string Committed = "你好";

    /// <summary>The events that a composition start raises.</summary>
    private const string StartEvents = "PreviewTextInputStart,TextInputStart";

    /// <summary>The events that a composition start and its completion raise.</summary>
    private const string StartAndCompleteEvents = "PreviewTextInputStart,TextInputStart,PreviewTextInput,TextInput";

    /// <summary>The first preedit starts the composition with the preedit text and the preview and start events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstPreeditStartsTheComposition()
    {
        var target = new Border();
        using var log = new CompositionLog(target);
        var router = new ImeCompositionRouter();

        router.SetPreedit(target, FirstPreedit, 1, null);

        await Assert.That(log.Names()).IsEqualTo(StartEvents);
        await Assert.That(log.Entries[0].CompositionText).IsEqualTo(FirstPreedit);
        await Assert.That(log.Entries[0].Text).IsEqualTo(string.Empty);
        await Assert.That(log.Entries[0].Composition).IsTypeOf<FrameworkTextComposition>();
        await Assert.That(router.IsComposing).IsTrue();
        await Assert.That(router.Target).IsSameReferenceAs(target);
    }

    /// <summary>Later preedits update the same composition, and a commit completes it with the committed text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdatesAndCommitCompleteTheSameComposition()
    {
        var target = new Border();
        using var log = new CompositionLog(target);
        var router = new ImeCompositionRouter();

        router.SetPreedit(target, FirstPreedit, -1, null);
        router.SetPreedit(target, SecondPreedit, -1, null);
        router.Commit(target, Committed);

        await Assert.That(log.Names()).IsEqualTo("PreviewTextInputStart,TextInputStart,PreviewTextInputUpdate,TextInputUpdate,PreviewTextInput,TextInput");
        await Assert.That(log.Entries[2].CompositionText).IsEqualTo(SecondPreedit);
        await Assert.That(log.Entries[4].Text).IsEqualTo(Committed);
        await Assert.That(log.Entries[4].CompositionText).IsEqualTo(string.Empty);
        await Assert.That(log.Entries[5].Text).IsEqualTo(Committed);
        await Assert.That(ReferenceEquals(log.Entries[0].Composition, log.Entries[5].Composition)).IsTrue();
        await Assert.That(router.IsComposing).IsFalse();
    }

    /// <summary>An empty preedit cancels the composition with an empty result, and an empty preedit without a composition does nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyPreeditCancelsTheComposition()
    {
        var target = new Border();
        using var log = new CompositionLog(target);
        var router = new ImeCompositionRouter();

        router.SetPreedit(target, string.Empty, -1, null);
        await Assert.That(log.Entries.Count).IsEqualTo(0);
        router.SetPreedit(target, FirstPreedit, -1, null);
        router.SetPreedit(target, string.Empty, -1, null);

        await Assert.That(log.Names()).IsEqualTo(StartAndCompleteEvents);
        await Assert.That(log.Entries[3].Text).IsEqualTo(string.Empty);
        await Assert.That(router.IsComposing).IsFalse();
    }

    /// <summary>Committed text without a composition is raised as one plain text input of the whole text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitWithoutCompositionRaisesPlainTextInput()
    {
        var target = new Border();
        using var log = new CompositionLog(target);
        var router = new ImeCompositionRouter();

        router.Commit(target, Committed);
        router.Commit(target, string.Empty);

        await Assert.That(log.Names()).IsEqualTo("PreviewTextInput,TextInput");
        await Assert.That(log.Entries[1].Text).IsEqualTo(Committed);
        await Assert.That(router.IsComposing).IsFalse();
    }

    /// <summary>A handled start event drops the composition and tells the input method to forget it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledStartDropsTheComposition()
    {
        var target = new Border();
        var resets = 0;
        TextCompositionEventHandler handle = static (_, e) => e.Handled = true;
        TextCompositionManager.AddPreviewTextInputStartHandler(target, handle);
        var router = new ImeCompositionRouter(() => resets++);

        router.SetPreedit(target, FirstPreedit, -1, null);
        TextCompositionManager.RemovePreviewTextInputStartHandler(target, handle);

        await Assert.That(router.IsComposing).IsFalse();
        await Assert.That(resets).IsEqualTo(1);
    }

    /// <summary>An application that completes the composition from an update handler ends it and resets the input method.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletionRequestedFromAnUpdateHandlerEndsTheComposition()
    {
        var target = new Border();
        var resets = 0;
        TextCompositionEventHandler complete = static (_, e) => e.TextComposition.Complete();
        TextCompositionManager.AddTextInputUpdateHandler(target, complete);
        var router = new ImeCompositionRouter(() => resets++);

        router.SetPreedit(target, FirstPreedit, -1, null);
        router.SetPreedit(target, SecondPreedit, -1, null);
        TextCompositionManager.RemoveTextInputUpdateHandler(target, complete);

        await Assert.That(router.IsComposing).IsFalse();
        await Assert.That(resets).IsEqualTo(1);
    }

    /// <summary>Completing keeps the preedit text as the result and resets the input method, and cancelling drops it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompleteKeepsThePreeditAndCancelDropsIt()
    {
        var target = new Border();
        using var log = new CompositionLog(target);
        var resets = 0;
        var router = new ImeCompositionRouter(() => resets++);

        router.SetPreedit(target, FirstPreedit, -1, null);
        router.Complete();
        router.SetPreedit(target, SecondPreedit, -1, null);
        router.Cancel();

        await Assert.That(log.Entries[2].Text).IsEqualTo(FirstPreedit);
        await Assert.That(log.Entries[6].Text).IsEqualTo(string.Empty);
        await Assert.That(resets).IsEqualTo(1);
        await Assert.That(router.IsComposing).IsFalse();
    }

    /// <summary>The composition type follows the element: rich text box, other framework element, and element without framework base.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositionTypeFollowsTheElement()
    {
        var rich = new RichTextBox();
        var plain = new UIElement();
        using var richLog = new CompositionLog(rich);
        using var plainLog = new CompositionLog(plain);
        var router = new ImeCompositionRouter();

        router.SetPreedit(rich, FirstPreedit, -1, null);
        router.Cancel();
        router.SetPreedit(plain, FirstPreedit, -1, null);
        router.Cancel();

        await Assert.That(richLog.Entries[0].Composition).IsTypeOf<FrameworkRichTextComposition>();
        await Assert.That(plainLog.Entries[0].Composition is FrameworkTextComposition).IsFalse();
        await Assert.That(plainLog.Entries[0].CompositionText).IsEqualTo(FirstPreedit);
    }

    /// <summary>A preedit for another element completes the composition of the first element with an empty result before it starts a new one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreeditForAnotherElementEndsTheFirstComposition()
    {
        var first = new Border();
        var second = new Border();
        using var firstLog = new CompositionLog(first);
        using var secondLog = new CompositionLog(second);
        var router = new ImeCompositionRouter();

        router.SetPreedit(first, FirstPreedit, -1, null);
        router.SetPreedit(second, SecondPreedit, -1, null);

        await Assert.That(firstLog.Names()).IsEqualTo(StartAndCompleteEvents);
        await Assert.That(firstLog.Entries[3].Text).IsEqualTo(string.Empty);
        await Assert.That(secondLog.Names()).IsEqualTo(StartEvents);
        await Assert.That(router.Target).IsSameReferenceAs(second);
    }

    /// <summary>A notification that an event handler sends while another is handled is ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedNotificationsAreIgnored()
    {
        var target = new Border();
        var router = new ImeCompositionRouter();
        TextCompositionEventHandler nested = (_, _) => router.SetPreedit(target, SecondPreedit, -1, null);
        TextCompositionManager.AddTextInputStartHandler(target, nested);
        using var log = new CompositionLog(target);

        router.SetPreedit(target, FirstPreedit, -1, null);
        TextCompositionManager.RemoveTextInputStartHandler(target, nested);

        await Assert.That(log.Names()).IsEqualTo(StartEvents);
        await Assert.That(router.IsComposing).IsTrue();
    }

    /// <summary>The router rejects missing arguments and negative deletion sizes, and an element without an editor does not delete.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RouterValidatesItsArguments()
    {
        var router = new ImeCompositionRouter();
        var target = new Border();

        await Assert.That(() => router.SetPreedit(null!, FirstPreedit, -1, null)).Throws<ArgumentNullException>();
        await Assert.That(() => router.SetPreedit(target, null!, -1, null)).Throws<ArgumentNullException>();
        await Assert.That(() => router.Commit(null!, FirstPreedit)).Throws<ArgumentNullException>();
        await Assert.That(() => router.DeleteSurroundingText(target, -1, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(router.DeleteSurroundingText(target, 1, 1)).IsFalse();
    }

    /// <summary>Records the composition events of an element together with the texts that the composition holds when each is raised.</summary>
    private sealed class CompositionLog : IDisposable
    {
        /// <summary>The observed UI element.</summary>
        private readonly UIElement _element;

        /// <summary>The handler that records each event.</summary>
        private readonly TextCompositionEventHandler _handler;

        /// <summary>Initializes a new instance of the <see cref="CompositionLog"/> class.</summary>
        /// <param name="element">The element to observe.</param>
        public CompositionLog(UIElement element)
        {
            _element = element;
            _handler = (_, e) => Entries.Add(new(e.RoutedEvent.Name, e.TextComposition.Text, e.TextComposition.CompositionText, e.TextComposition));
            TextCompositionManager.AddPreviewTextInputStartHandler(element, _handler);
            TextCompositionManager.AddTextInputStartHandler(element, _handler);
            TextCompositionManager.AddPreviewTextInputUpdateHandler(element, _handler);
            TextCompositionManager.AddTextInputUpdateHandler(element, _handler);
            TextCompositionManager.AddPreviewTextInputHandler(element, _handler);
            TextCompositionManager.AddTextInputHandler(element, _handler);
        }

        /// <summary>Gets the recorded events.</summary>
        public List<LogEntry> Entries { get; } = [];

        /// <summary>Joins the names of the recorded events.</summary>
        /// <returns>The comma separated names.</returns>
        public string Names() => string.Join(",", Entries.ConvertAll(static entry => entry.Name));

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

    /// <summary>One recorded composition event.</summary>
    /// <param name="Name">The name of the routed event.</param>
    /// <param name="Text">The result text at the time of the event.</param>
    /// <param name="CompositionText">The composition text at the time of the event.</param>
    /// <param name="Composition">The composition.</param>
    private sealed record LogEntry(string Name, string Text, string CompositionText, TextComposition Composition);
}
