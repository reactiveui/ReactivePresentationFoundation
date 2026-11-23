// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;
using System.Windows.Threading;
using RPF.Presentation.Automation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the synchronized input pattern: the peers expose it, and the input manager reports where the awaited input ends up.</summary>
[NotInParallel]
public sealed class SynchronizedInputTests
{
    /// <summary>Stores the provider of the test, so that the test can leave synchronized input mode.</summary>
    private ISynchronizedInputProvider? _provider;

    /// <summary>Leaves the synchronized input mode that a test may have left on.</summary>
    [After(Test)]
    public void AfterTest() => _provider?.Cancel();

    /// <summary>The peers of elements, content elements and 3-D elements list the pattern, and a peer gives one adaptor.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PeersListTheSynchronizedInputPattern()
    {
        AutomationPeer[] peers =
        [
            UIElementAutomationPeer.CreatePeerForElement(new Button())!,
            UIElementAutomationPeer.CreatePeerForElement(new TextBox())!,
            UIElementAutomationPeer.CreatePeerForElement(new ListBox())!,
            UIElementAutomationPeer.CreatePeerForElement(new Probe())!,
            UIElementAutomationPeer.CreatePeerForElement(new RadioButton())!,
            ContentElementAutomationPeer.CreatePeerForElement(new ContentProbe())!,
            UIElement3DAutomationPeer.CreatePeerForElement(new Element3DProbe())!,
        ];

        foreach (var peer in peers)
        {
            var pattern = peer.GetPattern(PatternInterface.SynchronizedInput);
            await Assert.That(pattern is ISynchronizedInputProvider).IsTrue();
            await Assert.That(ReferenceEquals(peer.GetPattern(PatternInterface.SynchronizedInput), pattern)).IsTrue();
        }
    }

    /// <summary>An input type that is not one of the six listed ones is rejected as WPF does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnInvalidInputTypeIsRejected()
    {
        var provider = ProviderOf(new Probe());

        await Assert.That(() => provider.StartListening((SynchronizedInputType)0)).Throws<ArgumentException>();
        await Assert.That(() => provider.StartListening((SynchronizedInputType)(-1))).Throws<ArgumentException>();
    }

    /// <summary>Listening is exclusive until it is cancelled, and a second element that starts to listen gets an invalid operation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OnlyOneElementListensUntilItIsCancelled()
    {
        var first = ProviderOf(new Probe());
        var second = (ISynchronizedInputProvider)UIElementAutomationPeer.CreatePeerForElement(new Probe())!.GetPattern(PatternInterface.SynchronizedInput)!;
        first.StartListening(SynchronizedInputType.KeyUp);

        await Assert.That(() => second.StartListening(SynchronizedInputType.KeyUp)).Throws<InvalidOperationException>();

        first.Cancel();
        second.StartListening(SynchronizedInputType.KeyUp);
        second.Cancel();
    }

    /// <summary>An input that the listening element handles reaches the target.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InputHandledByTheListeningElementReachesTheTarget()
    {
        var element = new Probe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(element).StartListening(SynchronizedInputType.KeyUp);

        Press(element, Keyboard.KeyUpEvent);

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedTarget]);
        await Assert.That(element.KeyUps).IsEqualTo(1);
    }

    /// <summary>An input that nobody handles ends at another element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InputNobodyHandlesReachesAnotherElement()
    {
        var element = new Probe();
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(element).StartListening(SynchronizedInputType.KeyUp);

        Press(element, Keyboard.KeyUpEvent);

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedOtherElement]);
    }

    /// <summary>An input that an element below the listening one handles ends at another element.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InputHandledBelowTheListeningElementReachesAnotherElement()
    {
        var child = new Probe { HandlesKeys = true };
        var parent = new PeerBorder { Child = child };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(parent).StartListening(SynchronizedInputType.KeyUp);

        Press(child, Keyboard.KeyUpEvent);

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedOtherElement]);
        await Assert.That(child.KeyUps).IsEqualTo(1);
    }

    /// <summary>An input that a visual child of the template handles counts as handled by the templated parent that listens.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InputHandledInsideTheTemplateReachesTheTemplatedParent()
    {
        var host = new TemplateHost { Template = new(typeof(TemplateHost)) { VisualTree = new(typeof(Probe)) } };
        _ = host.ApplyTemplate();
        var inner = (Probe)VisualTreeHelper.GetChild(host, 0);
        inner.HandlesKeys = true;
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(host).StartListening(SynchronizedInputType.KeyUp);

        Press(inner, Keyboard.KeyUpEvent);

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedTarget]);
    }

    /// <summary>An input of another type is discarded at once and the input manager leaves synchronized input mode.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InputOfAnotherTypeIsDiscarded()
    {
        var element = new Probe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        var provider = ProviderOf(element);
        provider.StartListening(SynchronizedInputType.KeyUp);

        _ = InputManager.Current.ProcessInput(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent, Source = element });

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputDiscarded]);
        await Assert.That(element.MouseDowns).IsEqualTo(0);
        provider.StartListening(SynchronizedInputType.KeyUp);
    }

    /// <summary>A key down is reported after the text input that follows it, once input has been processed, and not before.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeyDownIsReportedAfterTheTextInput()
    {
        var element = new Probe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(element).StartListening(SynchronizedInputType.KeyDown);

        Press(element, Keyboard.KeyDownEvent);
        var beforeIdle = Synchronized(recorder).Count;
        Pump();

        await Assert.That(beforeIdle).IsEqualTo(0);
        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedTarget]);
    }

    /// <summary>A mouse button of the other side does not count as the input that is awaited.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AMouseButtonOfTheOtherSideDoesNotCountAsOpportunity()
    {
        var element = new Probe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(element).StartListening(SynchronizedInputType.MouseLeftButtonDown);

        _ = InputManager.Current.ProcessInput(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right) { RoutedEvent = Mouse.MouseDownEvent, Source = element });
        Pump();

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedOtherElement]);
    }

    /// <summary>A left button press is reported after the button event that follows the generic mouse down, which is where a button handles it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AButtonPressIsReportedAfterTheButtonEvent()
    {
        var element = new Probe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        ProviderOf(element).StartListening(SynchronizedInputType.MouseLeftButtonDown);

        _ = InputManager.Current.ProcessInput(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.MouseDownEvent, Source = element });
        var beforeButtonEvent = Synchronized(recorder).Count;
        _ = InputManager.Current.ProcessInput(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = element });
        Pump();

        await Assert.That(beforeButtonEvent).IsEqualTo(0);
        await Assert.That(element.ButtonDowns).IsEqualTo(1);
        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedTarget]);
    }

    /// <summary>A cancelled listening reports nothing and the input is processed as usual.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CancelledListeningReportsNothing()
    {
        var element = new Probe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        var provider = ProviderOf(element);
        provider.StartListening(SynchronizedInputType.KeyUp);
        provider.Cancel();

        Press(element, Keyboard.KeyUpEvent);

        await Assert.That(Synchronized(recorder)).IsEmpty();
        await Assert.That(element.KeyUps).IsEqualTo(1);
    }

    /// <summary>A content element listens and reports as an element does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AContentElementListens()
    {
        var content = new ContentProbe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        var provider = Remember((ISynchronizedInputProvider)ContentElementAutomationPeer.CreatePeerForElement(content)!.GetPattern(PatternInterface.SynchronizedInput)!);
        provider.StartListening(SynchronizedInputType.KeyUp);

        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.A) { RoutedEvent = Keyboard.KeyUpEvent, Source = content });

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedTarget]);
    }

    /// <summary>A 3-D element listens and reports as an element does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AnElement3DListens()
    {
        var element = new Element3DProbe { HandlesKeys = true };
        var recorder = new UiaTextTestSupport.EventRecorder();
        using var registration = AutomationPeerObservers.Register(recorder);
        var provider = Remember((ISynchronizedInputProvider)UIElement3DAutomationPeer.CreatePeerForElement(element)!.GetPattern(PatternInterface.SynchronizedInput)!);
        provider.StartListening(SynchronizedInputType.KeyUp);

        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.A) { RoutedEvent = Keyboard.KeyUpEvent, Source = element });

        await Assert.That(Synchronized(recorder)).IsEquivalentTo([AutomationEvents.InputReachedTarget]);
    }

    /// <summary>Runs the operations that were queued for the dispatcher of the thread, at the background priority too.</summary>
    private static void Pump() => Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);

    /// <summary>Stages a key event on an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The event.</param>
    private static void Press(UIElement element, RoutedEvent routedEvent) =>
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.A) { RoutedEvent = routedEvent, Source = element });

    /// <summary>Gets the events of the synchronized input pattern that were raised.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The events in the order they were raised.</returns>
    private static List<AutomationEvents> Synchronized(UiaTextTestSupport.EventRecorder recorder)
    {
        List<AutomationEvents> events = [];
        foreach (var raised in recorder.Events)
        {
            if (raised is AutomationEvents.InputReachedTarget or AutomationEvents.InputReachedOtherElement or AutomationEvents.InputDiscarded)
            {
                events.Add(raised);
            }
        }

        return events;
    }

    /// <summary>Keeps a provider so that the clean-up of the test cancels it.</summary>
    /// <param name="provider">The provider to cancel after the test.</param>
    /// <returns>The same provider.</returns>
    private ISynchronizedInputProvider Remember(ISynchronizedInputProvider provider)
    {
        _provider = provider;
        return provider;
    }

    /// <summary>Gets the provider of an element and remembers it for the clean-up.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The provider.</returns>
    private ISynchronizedInputProvider ProviderOf(UIElement element)
    {
        _provider = (ISynchronizedInputProvider)UIElementAutomationPeer.CreatePeerForElement(element)!.GetPattern(PatternInterface.SynchronizedInput)!;
        return _provider;
    }

    /// <summary>A border with an automation peer.</summary>
    private sealed class PeerBorder : Border
    {
        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
    }

    /// <summary>An element with an automation peer that can handle key and mouse input.</summary>
    private sealed class Probe : FrameworkElement
    {
        /// <summary>Gets or sets whether the element handles the keys it receives.</summary>
        internal bool HandlesKeys { get; set; }

        /// <summary>Gets the number of key up events the element received.</summary>
        internal int KeyUps { get; private set; }

        /// <summary>Gets the number of left button down events the element received.</summary>
        internal int ButtonDowns { get; private set; }

        /// <summary>Gets the number of mouse down events the element received.</summary>
        internal int MouseDowns { get; private set; }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);

        /// <inheritdoc/>
        protected override void OnKeyUp(KeyEventArgs e)
        {
            KeyUps++;
            e.Handled |= HandlesKeys;
        }

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e) => e.Handled |= HandlesKeys;

        /// <inheritdoc/>
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            ButtonDowns++;
            e.Handled |= HandlesKeys;
        }

        /// <inheritdoc/>
        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            MouseDowns++;
            e.Handled |= HandlesKeys;
        }
    }

    /// <summary>A control with an automation peer, used as the owner of a template.</summary>
    private sealed class TemplateHost : Control
    {
        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkElementAutomationPeer(this);
    }

    /// <summary>A content element with an automation peer that can handle keys.</summary>
    private sealed class ContentProbe : FrameworkContentElement
    {
        /// <summary>Gets or sets whether the element handles the keys it receives.</summary>
        internal bool HandlesKeys { get; set; }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new FrameworkContentElementAutomationPeer(this);

        /// <inheritdoc/>
        protected override void OnKeyUp(KeyEventArgs e) => e.Handled |= HandlesKeys;
    }

    /// <summary>A 3-D element with an automation peer that can handle keys.</summary>
    private sealed class Element3DProbe : UIElement3D
    {
        /// <summary>Gets or sets whether the element handles the keys it receives.</summary>
        internal bool HandlesKeys { get; set; }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new UIElement3DAutomationPeer(this);

        /// <inheritdoc/>
        protected override void OnKeyUp(KeyEventArgs e) => e.Handled |= HandlesKeys;
    }
}
#endif
