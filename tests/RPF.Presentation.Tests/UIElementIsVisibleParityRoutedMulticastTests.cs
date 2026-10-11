// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks that typed routed handlers retain WPF registration boundaries.</summary>
/// <remarks>
/// Expectations follow dotnet/wpf EventHandlersStore.AddRoutedEventHandler and
/// RemoveRoutedEventHandler, and RoutedEventHandlerInfo.InvokeHandler: store the
/// whole delegate, remove the first equal registration, and check handled state
/// once per registration. Native WPF execution remains unverified.
/// </remarks>
[NotInParallel]
public sealed class UIElementIsVisibleParityRoutedMulticastTests
{
    /// <summary>The event accepting the exact custom handler or RoutedEventHandler fallback.</summary>
    private static readonly RoutedEvent TypedEvent = EventManager.RegisterRoutedEvent(
        "IsVisibleParityMulticast",
        RoutingStrategy.Direct,
        typeof(ExactEventHandler),
        typeof(UIElementIsVisibleParityRoutedMulticastTests));

    /// <summary>The exact handler type whose full delegate reaches the virtual hook.</summary>
    /// <param name="sender">The route element.</param>
    /// <param name="args">The event data.</param>
    private delegate void ExactEventHandler(object sender, RoutedEventArgs args);

    /// <summary>Removal selects the first equal registration instead of the last duplicate.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemovalPreservesOrderAfterFirstDuplicate(bool fallback)
    {
        var element = new UIElement();
        var first = CreateHandler(fallback, RecordFirst);
        var second = CreateHandler(fallback, RecordSecond);
        element.AddHandler(TypedEvent, first);
        element.AddHandler(TypedEvent, second);
        element.AddHandler(TypedEvent, first);

        element.RemoveHandler(TypedEvent, first);
        var args = Raise(element);

        await Assert.That(string.Join(",", args.Calls)).IsEqualTo("B,A");
    }

    /// <summary>A component cannot remove part of a stored multicast registration.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ComponentRemovalPreservesWholeMulticastRegistration(bool fallback)
    {
        var element = new UIElement();
        var first = CreateHandler(fallback, RecordFirst);
        var second = CreateHandler(fallback, RecordSecond);
        var multicast = Delegate.Combine(first, second);
        element.AddHandler(TypedEvent, multicast);

        element.RemoveHandler(TypedEvent, first);
        var args = Raise(element);

        await Assert.That(string.Join(",", args.Calls)).IsEqualTo("A,B");
    }

    /// <summary>A multicast removal cannot span separate registration entries.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MulticastRemovalPreservesSeparateRegistrations(bool fallback)
    {
        var element = new UIElement();
        var first = CreateHandler(fallback, RecordFirst);
        var second = CreateHandler(fallback, RecordSecond);
        element.AddHandler(TypedEvent, first);
        element.AddHandler(TypedEvent, second);

        element.RemoveHandler(TypedEvent, Delegate.Combine(first, second));
        var args = Raise(element);

        await Assert.That(string.Join(",", args.Calls)).IsEqualTo("A,B");
    }

    /// <summary>Handled state changes affect subsequent registrations after the whole multicast finishes.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MulticastFinishesBeforeNextRegistrationChecksHandledState(bool fallback)
    {
        var element = new UIElement();
        var first = CreateHandler(fallback, RecordFirstAndHandle);
        var second = CreateHandler(fallback, RecordSecond);
        element.AddHandler(TypedEvent, Delegate.Combine(first, second));
        element.AddHandler(TypedEvent, CreateHandler(fallback, RecordSkipped));
        element.AddHandler(TypedEvent, CreateHandler(fallback, RecordHandled), true);

        var args = Raise(element);

        await Assert.That(string.Join(",", args.Calls)).IsEqualTo("A,B,handled");
        await Assert.That(args.Handled).IsTrue();
    }

    /// <summary>Handled-events eligibility applies to an entire multicast registration.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <param name="handledEventsToo">Whether the registration accepts an already handled event.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AlreadyHandledEventChecksMulticastRegistrationOnce(bool fallback, bool handledEventsToo)
    {
        var element = new UIElement();
        var first = CreateHandler(fallback, RecordFirst);
        var second = CreateHandler(fallback, RecordSecond);
        element.AddHandler(TypedEvent, Delegate.Combine(first, second), handledEventsToo);
        var args = new RecordingEventArgs { Handled = true };

        element.RaiseEvent(args);

        await Assert.That(string.Join(",", args.Calls)).IsEqualTo(handledEventsToo ? "A,B" : string.Empty);
    }

    /// <summary>A multicast clearing handled state permits the next ordinary registration.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MulticastClearingHandledStateMakesNextRegistrationEligible(bool fallback)
    {
        var element = new UIElement();
        var clearing = CreateHandler(fallback, static (_, args) =>
        {
            ((RecordingEventArgs)args).Calls.Add("clear");
            args.Handled = false;
        });
        var second = CreateHandler(fallback, RecordSecond);
        element.AddHandler(TypedEvent, Delegate.Combine(clearing, second), true);
        element.AddHandler(TypedEvent, CreateHandler(fallback, RecordFirst));
        var raisedArgs = new RecordingEventArgs { Handled = true };

        element.RaiseEvent(raisedArgs);

        await Assert.That(string.Join(",", raisedArgs.Calls)).IsEqualTo("clear,B,A");
        await Assert.That(raisedArgs.Handled).IsFalse();
    }

    /// <summary>First-match removal ignores the registration's handled-events flag.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <param name="firstHandledEventsToo">Whether the first duplicate accepts handled events.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DuplicateRemovalIgnoresHandledEventsFlag(bool fallback, bool firstHandledEventsToo)
    {
        var element = new UIElement();
        var handler = CreateHandler(fallback, RecordFirst);
        element.AddHandler(TypedEvent, handler, firstHandledEventsToo);
        element.AddHandler(TypedEvent, handler, !firstHandledEventsToo);
        element.RemoveHandler(TypedEvent, handler);
        var args = new RecordingEventArgs { Handled = true };

        element.RaiseEvent(args);

        await Assert.That(string.Join(",", args.Calls)).IsEqualTo(firstHandledEventsToo ? string.Empty : "A");
        var unhandled = Raise(element);
        await Assert.That(string.Join(",", unhandled.Calls)).IsEqualTo("A");
    }

    /// <summary>Delegate equality removes an independently reconstructed multicast registration.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReconstructedEqualMulticastRemovesRegistration(bool fallback)
    {
        var element = new UIElement();
        Delegate registeredFirst = fallback ? new RoutedEventHandler(RecordFirst) : new ExactEventHandler(RecordFirst);
        Delegate registeredSecond = fallback ? new RoutedEventHandler(RecordSecond) : new ExactEventHandler(RecordSecond);
        Delegate reconstructedFirst = fallback ? new RoutedEventHandler(RecordFirst) : new ExactEventHandler(RecordFirst);
        Delegate reconstructedSecond = fallback ? new RoutedEventHandler(RecordSecond) : new ExactEventHandler(RecordSecond);
        var registered = Delegate.Combine(registeredFirst, registeredSecond);
        var reconstructed = Delegate.Combine(reconstructedFirst, reconstructedSecond);
        element.AddHandler(TypedEvent, registered);

        await Assert.That(ReferenceEquals(registered, reconstructed)).IsFalse();
        await Assert.That(registered.Equals(reconstructed)).IsTrue();
        element.RemoveHandler(TypedEvent, reconstructed);
        var args = Raise(element);

        await Assert.That(args.Calls.Count).IsEqualTo(0);
    }

    /// <summary>The custom event-arguments hook receives and invokes the original full multicast once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExactMulticastReachesVirtualHookAsOneDelegate()
    {
        var element = new UIElement();
        ExactEventHandler multicast = RecordFirst;
        multicast += RecordSecond;
        element.AddHandler(TypedEvent, (Delegate)multicast);

        var args = new RecordingEventArgs { InvokeExactHandler = true };
        element.RaiseEvent(args);

        await Assert.That(args.HookCalls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(args.ObservedHandler, multicast)).IsTrue();
        await Assert.That(ReferenceEquals(args.ObservedTarget, element)).IsTrue();
        await Assert.That(string.Join(",", args.Calls)).IsEqualTo("A,B");
    }

    /// <summary>A throwing multicast callback preserves exception identity and stops all later callbacks.</summary>
    /// <param name="fallback">Whether to exercise the universal fallback delegate.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingMulticastStopsDispatchAndPreservesException(bool fallback)
    {
        var element = new UIElement();
        var expected = new InvalidOperationException("multicast callback");
        var throwing = CreateHandler(fallback, (_, args) =>
        {
            ((RecordingEventArgs)args).Calls.Add("throw");
            throw expected;
        });
        var second = CreateHandler(fallback, RecordSecond);
        element.AddHandler(TypedEvent, Delegate.Combine(throwing, second));
        element.AddHandler(TypedEvent, CreateHandler(fallback, RecordHandled), true);
        var raisedArgs = new RecordingEventArgs();

        var observed = await Assert.That(() => element.RaiseEvent(raisedArgs)).Throws<InvalidOperationException>();

        await Assert.That(ReferenceEquals(observed, expected)).IsTrue();
        await Assert.That(string.Join(",", raisedArgs.Calls)).IsEqualTo("throw");
    }

    /// <summary>Constructs an exact or fallback delegate without using the concrete compatibility overload.</summary>
    /// <param name="fallback">Whether to construct a fallback handler.</param>
    /// <param name="callback">The callback to adapt.</param>
    /// <returns>The legal routed handler.</returns>
    private static Delegate CreateHandler(bool fallback, Action<object, RoutedEventArgs> callback) => fallback
        ? new RoutedEventHandler(callback.Invoke)
        : new ExactEventHandler(callback.Invoke);

    /// <summary>Raises fresh recording arguments.</summary>
    /// <param name="element">The route target.</param>
    /// <returns>The recorded event data.</returns>
    private static RecordingEventArgs Raise(UIElement element)
    {
        var args = new RecordingEventArgs();
        element.RaiseEvent(args);
        return args;
    }

    /// <summary>Records the first callback.</summary>
    /// <param name="sender">The route target.</param>
    /// <param name="args">The recording data.</param>
    private static void RecordFirst(object sender, RoutedEventArgs args) => ((RecordingEventArgs)args).Calls.Add("A");

    /// <summary>Records the second callback.</summary>
    /// <param name="sender">The route target.</param>
    /// <param name="args">The recording data.</param>
    private static void RecordSecond(object sender, RoutedEventArgs args) => ((RecordingEventArgs)args).Calls.Add("B");

    /// <summary>Records and handles an event during the first multicast callback.</summary>
    /// <param name="sender">The route target.</param>
    /// <param name="args">The recording data.</param>
    private static void RecordFirstAndHandle(object sender, RoutedEventArgs args)
    {
        RecordFirst(sender, args);
        args.Handled = true;
    }

    /// <summary>Records a registration that must be skipped after handling.</summary>
    /// <param name="sender">The route target.</param>
    /// <param name="args">The recording data.</param>
    private static void RecordSkipped(object sender, RoutedEventArgs args) => ((RecordingEventArgs)args).Calls.Add("skipped");

    /// <summary>Records a registration accepting handled events.</summary>
    /// <param name="sender">The route target.</param>
    /// <param name="args">The recording data.</param>
    private static void RecordHandled(object sender, RoutedEventArgs args) => ((RecordingEventArgs)args).Calls.Add("handled");

    /// <summary>Records route callbacks and invokes exact custom delegates through the virtual hook.</summary>
    private sealed class RecordingEventArgs : RoutedEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="RecordingEventArgs"/> class.</summary>
        public RecordingEventArgs()
            : base(TypedEvent)
        {
        }

        /// <summary>Gets the ordered callback names.</summary>
        public List<string> Calls { get; } = [];

        /// <summary>Gets a value indicating whether the hook invokes the custom delegate directly.</summary>
        public bool InvokeExactHandler { get; init; }

        /// <summary>Gets the number of virtual dispatches.</summary>
        public int HookCalls { get; private set; }

        /// <summary>Gets the last original delegate passed to the hook.</summary>
        public Delegate? ObservedHandler { get; private set; }

        /// <summary>Gets the last target passed to the hook.</summary>
        public object? ObservedTarget { get; private set; }

        /// <inheritdoc/>
        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
        {
            HookCalls++;
            ObservedHandler = genericHandler;
            ObservedTarget = genericTarget;
            if (InvokeExactHandler && genericHandler is ExactEventHandler exact)
            {
                exact(genericTarget, this);
            }
            else
            {
                base.InvokeEventHandler(genericHandler, genericTarget);
            }
        }
    }
}
