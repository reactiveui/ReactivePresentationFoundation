// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks focus release and complete gesture cancellation across ancestor lifecycle changes.</summary>
[NotInParallel]
public sealed class InteractionFocusLifetimeTests
{
    /// <summary>Eligibility changes cancel the drag immediately and release keyboard focus at input processing.</summary>
    /// <param name="change">The ancestor lifecycle change.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Hidden")]
    [Arguments("Collapsed")]
    [Arguments("Disabled")]
    [Arguments("Detached")]
    public async Task AncestorLifetimeChangeCancelsFocusedGesture(string change)
    {
        var owner = new Grid();
        var ancestor = new Grid();
        var thumb = new Thumb { Focusable = true };
        _ = owner.Children.Add(ancestor);
        _ = ancestor.Children.Add(thumb);
        var completed = new List<DragCompletedEventArgs>();
        thumb.DragCompleted += (_, args) => completed.Add(args);
        thumb.DispatchPointerPressed(new());
        var started = thumb.IsDragging;
        var initiallyFocused = thumb.IsKeyboardFocused && ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, thumb);
        ChangeLifetime(owner, ancestor, change);
        var draggingAfterChange = thumb.IsDragging;
        var focusedBeforePump = thumb.IsKeyboardFocused && ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, thumb);
        thumb.Dispatcher.Pump();
        var localFocusAfterChange = thumb.IsKeyboardFocused;
        var globalFocusAfterChange = System.Windows.Input.Keyboard.FocusedElement;
        var completionCount = completed.Count;
        var canceled = completionCount == 1 && completed[0].Canceled;
        thumb.CancelDrag();
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(started).IsTrue();
        await Assert.That(initiallyFocused).IsTrue();
        await Assert.That(draggingAfterChange).IsFalse();
        await Assert.That(focusedBeforePump).IsEqualTo(change != "Detached");
        await Assert.That(localFocusAfterChange).IsFalse();
        await Assert.That(globalFocusAfterChange).IsNull();
        await Assert.That(completionCount).IsEqualTo(1);
        await Assert.That(canceled).IsTrue();
    }

    /// <summary>Cancellation failures finish sibling cleanup, and deferred focus failures use dispatcher routing.</summary>
    /// <param name="change">The ancestor lifecycle change.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Hidden")]
    [Arguments("Collapsed")]
    [Arguments("Disabled")]
    [Arguments("Detached")]
    public async Task CancellationFailuresStillReleaseFocusAndFinishSiblingGestures(string change)
    {
        const int ExpectedCompletions = 2;
        var scenario = new ThrowingScenario();
        scenario.Start();
        var initialGestures = scenario.InitiallyDragging;
        var initialFocus = scenario.InitiallyFocused;
        var firstFailure = scenario.FirstFailure;
        var snapshot = scenario.Change(change);
        scenario.Cleanup();
        await Assert.That(initialGestures).IsTrue();
        await Assert.That(initialFocus).IsTrue();
        await Assert.That(snapshot.Failure).IsSameReferenceAs(firstFailure);
        await Assert.That(snapshot.FocusFailure is ArgumentException).IsEqualTo(change != "Detached");
        await Assert.That(snapshot.FirstDragging).IsFalse();
        await Assert.That(snapshot.SecondDragging).IsFalse();
        await Assert.That(snapshot.FirstFocused).IsFalse();
        await Assert.That(snapshot.SecondFocused).IsFalse();
        await Assert.That(snapshot.FocusedElement).IsNull();
        await Assert.That(snapshot.Completions.Length).IsEqualTo(ExpectedCompletions);
        await Assert.That(snapshot.Completions[0].Canceled).IsTrue();
        await Assert.That(snapshot.Completions[1].Canceled).IsTrue();
        await Assert.That(snapshot.CanceledBeforeFocusEvent).IsTrue();
    }

    /// <summary>Applies an ancestor lifecycle mutation using public control contracts.</summary>
    /// <param name="owner">The ancestor's visual parent.</param>
    /// <param name="ancestor">The affected subtree root.</param>
    /// <param name="change">The lifecycle transition.</param>
    private static void ChangeLifetime(Grid owner, Grid ancestor, string change)
    {
        if (change == "Disabled")
        {
            ancestor.IsEnabled = false;
            return;
        }

        if (change is "Hidden" or "Collapsed")
        {
            ancestor.Visibility = change == "Hidden" ? Visibility.Hidden : Visibility.Collapsed;
            return;
        }

        _ = owner.Children.Remove(ancestor);
    }

    /// <summary>Stores all dispatcher-owned observations before asynchronous assertions.</summary>
    /// <param name="Failure">The first propagated callback failure.</param>
    /// <param name="FocusFailure">The separately dispatched focus callback failure.</param>
    /// <param name="FocusedElement">The global focus after cancellation.</param>
    /// <param name="FirstFocused">The first thumb's local keyboard state.</param>
    /// <param name="SecondFocused">The second thumb's local keyboard state.</param>
    /// <param name="FirstDragging">The first gesture's active state.</param>
    /// <param name="SecondDragging">The second gesture's active state.</param>
    /// <param name="CanceledBeforeFocusEvent">Whether both gestures ended before the focus-loss callback.</param>
    /// <param name="Completions">The ordered cancellation notifications.</param>
    private readonly record struct CleanupSnapshot(
        Exception? Failure,
        Exception? FocusFailure,
        IInputElement? FocusedElement,
        bool FirstFocused,
        bool SecondFocused,
        bool FirstDragging,
        bool SecondDragging,
        bool CanceledBeforeFocusEvent,
        DragCompletedEventArgs[] Completions);

    /// <summary>Raises failures in two sibling cancellations and the final focus notification.</summary>
    private sealed class ThrowingScenario
    {
        /// <summary>The containing visual tree.</summary>
        private readonly Grid _owner = new();

        /// <summary>The ancestor affected by the lifecycle mutation.</summary>
        private readonly Grid _ancestor = new();

        /// <summary>The first active gesture and eventual focus owner.</summary>
        private readonly Thumb _first = new() { Focusable = true };

        /// <summary>The second active gesture.</summary>
        private readonly Thumb _second = new() { Focusable = true };

        /// <summary>The ordered completion notifications.</summary>
        private readonly List<DragCompletedEventArgs> _completed = [];

        /// <summary>The first failing drag handler.</summary>
        private readonly DragCompletedEventHandler _firstCompletion;

        /// <summary>The second failing drag handler.</summary>
        private readonly DragCompletedEventHandler _secondCompletion;

        /// <summary>The failing focus-loss handler.</summary>
        private readonly RoutedEventHandler _focusLoss;

        /// <summary>Whether both gestures were already canceled when keyboard focus was released.</summary>
        private bool _canceledBeforeFocusEvent;

        /// <summary>The failure from deferred focus processing, when eligibility changed.</summary>
        private Exception? _focusFailure;

        /// <summary>Initializes a new instance of the <see cref="ThrowingScenario"/> class.</summary>
        internal ThrowingScenario()
        {
            _ = _owner.Children.Add(_ancestor);
            _ = _ancestor.Children.Add(_first);
            _ = _ancestor.Children.Add(_second);
            _firstCompletion = FailureHandler(FirstFailure);
            _secondCompletion = FailureHandler(new NotSupportedException("Second cancellation failure."));
            _focusLoss = (_, _) =>
            {
                _canceledBeforeFocusEvent = !_first.IsDragging && !_second.IsDragging;
                throw new ArgumentException("Focus notification failure.");
            };
            _first.DragCompleted += _firstCompletion;
            _second.DragCompleted += _secondCompletion;
        }

        /// <summary>Gets the exception which must survive later callback failures.</summary>
        internal InvalidOperationException FirstFailure { get; } = new("First cancellation failure.");

        /// <summary>Gets whether both gestures began before the lifecycle mutation.</summary>
        internal bool InitiallyDragging { get; private set; }

        /// <summary>Gets whether the first active thumb owned keyboard focus before the mutation.</summary>
        internal bool InitiallyFocused { get; private set; }

        /// <summary>Starts both gestures and moves keyboard focus to the first cancellation target.</summary>
        internal void Start()
        {
            _first.DispatchPointerPressed(new());
            _second.DispatchPointerPressed(new());
            _ = _first.Focus();
            _first.LostFocus += _focusLoss;
            InitiallyDragging = _first.IsDragging && _second.IsDragging;
            InitiallyFocused = _first.IsKeyboardFocused && ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, _first);
        }

        /// <summary>Captures complete cleanup state without allowing callback failures to escape the test setup.</summary>
        /// <param name="change">The ancestor lifecycle change.</param>
        /// <returns>The final interaction state and first failure.</returns>
        internal CleanupSnapshot Change(string change)
        {
            Exception? failure = null;
            try
            {
                ChangeLifetime(_owner, _ancestor, change);
            }
            catch (Exception error)
            {
                failure = error;
            }

            try
            {
                _first.Dispatcher.Pump();
            }
            catch (Exception error)
            {
                _focusFailure = error;
            }

            return new(
                failure,
                _focusFailure,
                System.Windows.Input.Keyboard.FocusedElement,
                _first.IsKeyboardFocused,
                _second.IsKeyboardFocused,
                _first.IsDragging,
                _second.IsDragging,
                _canceledBeforeFocusEvent,
                _completed.ToArray());
        }

        /// <summary>Removes failing handlers and clears test-owned interaction after taking the result snapshot.</summary>
        internal void Cleanup()
        {
            _first.DragCompleted -= _firstCompletion;
            _second.DragCompleted -= _secondCompletion;
            _first.LostFocus -= _focusLoss;
            _first.CancelDrag();
            _second.CancelDrag();
            _ = System.Windows.Input.Keyboard.Focus(null);
        }

        /// <summary>Creates a completion handler that records cancellation before propagating its failure.</summary>
        /// <param name="failure">The callback failure.</param>
        /// <returns>The typed completion handler.</returns>
        private DragCompletedEventHandler FailureHandler(Exception failure) => (_, args) =>
        {
            _completed.Add(args);
            throw failure;
        };
    }
}
