// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies that the input dispatcher turns native input method notifications into composition events on the focused element.</summary>
[NotInParallel]
public sealed class WindowInputDispatcherTextInputTests
{
    /// <summary>The preedit text of the checks.</summary>
    private const string Preedit = "ni";

    /// <summary>The committed text of the checks.</summary>
    private const string Committed = "你";

    /// <summary>The number of code units the second deletion argument and the caret use.</summary>
    private const int Two = 2;

    /// <summary>A preedit stream followed by a commit raises start, update and text input events on the focused element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreeditStreamBecomesOneComposition()
    {
        var (root, target) = CreateRoot();
        var log = new List<string>();
        using var subscription = Subscribe(target, log);
        var input = new WindowInputDispatcher(root);
        try
        {
            input.DispatchTextInput(NativeTextInputEvent.Preedit("n"));
            var composing = input.IsComposing;
            input.DispatchTextInput(NativeTextInputEvent.Preedit(Preedit, Two));
            input.DispatchTextInput(NativeTextInputEvent.Commit(Committed));

            await Assert.That(composing).IsTrue();
            await Assert.That(input.IsComposing).IsFalse();
            await Assert.That(string.Join(",", log)).IsEqualTo(
                $"PreviewTextInputStart:n|,TextInputStart:n|,PreviewTextInputUpdate:ni|,TextInputUpdate:ni|,PreviewTextInput:|{Committed},TextInput:|{Committed}");
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }
    }

    /// <summary>A preedit that becomes empty without a commit completes the composition with an empty text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyPreeditWithoutCommitCancelsTheComposition()
    {
        var (root, target) = CreateRoot();
        var log = new List<string>();
        using var subscription = Subscribe(target, log);
        var input = new WindowInputDispatcher(root);
        try
        {
            input.DispatchTextInput(NativeTextInputEvent.Preedit(Preedit));
            input.DispatchTextInput(NativeTextInputEvent.Preedit(string.Empty));

            await Assert.That(string.Join(",", log)).IsEqualTo("PreviewTextInputStart:ni|,TextInputStart:ni|,PreviewTextInput:|,TextInput:|");
            await Assert.That(input.IsComposing).IsFalse();
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }
    }

    /// <summary>A commit without a preedit keeps the plain text input path of committed scalars.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommitWithoutPreeditIsPlainTextInput()
    {
        var (root, target) = CreateRoot();
        var log = new List<string>();
        using var subscription = Subscribe(target, log);
        var input = new WindowInputDispatcher(root);
        try
        {
            input.DispatchTextInput(NativeTextInputEvent.Commit(Committed + Committed));

            await Assert.That(string.Join(",", log)).IsEqualTo($"PreviewTextInput:|{Committed}{Committed},TextInput:|{Committed}{Committed}");
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }
    }

    /// <summary>Notifications without a focused element end the composition and raise nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NotificationsWithoutFocusRaiseNothing()
    {
        var (root, target) = CreateRoot();
        var log = new List<string>();
        using var subscription = Subscribe(target, log);
        var input = new WindowInputDispatcher(root);
        _ = Keyboard.Focus(null);

        input.DispatchTextInput(NativeTextInputEvent.Preedit(Preedit));
        input.DispatchTextInput(NativeTextInputEvent.Commit(Committed));

        await Assert.That(log.Count).IsEqualTo(0);
        await Assert.That(input.IsComposing).IsFalse();
    }

    /// <summary>A reset completes the composition with its preedit text and tells the backend, and a reset without composition still tells the backend.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResetCompletesTheCompositionAndNotifiesTheBackend()
    {
        var (root, target) = CreateRoot();
        var log = new List<string>();
        using var subscription = Subscribe(target, log);
        var resets = 0;
        var input = new WindowInputDispatcher(root) { ResetNativeTextInput = () => resets++ };
        try
        {
            input.ResetTextInput();
            await Assert.That(resets).IsEqualTo(1);
            input.DispatchTextInput(NativeTextInputEvent.Preedit(Preedit));
            input.ResetTextInput();

            await Assert.That(resets).IsEqualTo(Two);
            await Assert.That(string.Join(",", log)).IsEqualTo("PreviewTextInputStart:ni|,TextInputStart:ni|,PreviewTextInput:|ni,TextInput:|ni");
            await Assert.That(input.IsComposing).IsFalse();
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }
    }

    /// <summary>The fake backend delivers its notifications in order and reports an empty queue.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackendQueueDeliversNotificationsInOrder()
    {
        var backend = new FakeTextInputBackend();
        backend.Queue.Enqueue(NativeTextInputEvent.Commit(Committed));
        backend.Queue.Enqueue(NativeTextInputEvent.Delete(1, Two));

        var first = backend.NextTextInputEvent(1, out var a);
        var second = backend.NextTextInputEvent(1, out var b);
        var third = backend.NextTextInputEvent(1, out _);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(a.Kind).IsEqualTo(NativeTextInputEventKind.Commit);
        await Assert.That(second).IsEqualTo(1);
        await Assert.That(b.DeleteBefore).IsEqualTo(1);
        await Assert.That(b.DeleteAfter).IsEqualTo(Two);
        await Assert.That(third).IsEqualTo(0);
    }

    /// <summary>Creates a root with one focused element.</summary>
    /// <returns>The root and the focused element.</returns>
    private static (Grid Root, UIElement Target) CreateRoot()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        _ = target.Focus();
        return (root, target);
    }

    /// <summary>Logs the preview text input, text input and composition events of an element with their texts.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="log">The list that receives the entries.</param>
    /// <returns>The scope that removes the handlers.</returns>
    private static Subscription Subscribe(UIElement element, List<string> log) => new(element, log);

    /// <summary>Holds the handlers that log composition events until it is disposed.</summary>
    private sealed class Subscription : IDisposable
    {
        /// <summary>The observed element.</summary>
        private readonly UIElement _element;

        /// <summary>The handler that records each event.</summary>
        private readonly TextCompositionEventHandler _handler;

        /// <summary>Initializes a new instance of the <see cref="Subscription"/> class.</summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="log">The list that receives the entries.</param>
        public Subscription(UIElement element, List<string> log)
        {
            _element = element;
            _handler = (_, e) => log.Add($"{e.RoutedEvent.Name}:{e.TextComposition.CompositionText}|{e.Text}");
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
