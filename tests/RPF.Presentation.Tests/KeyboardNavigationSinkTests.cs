// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that the keyboard navigation hands focus to keyboard input sinks as WPF does: TabInto for a sink that is the next stop,
/// OnNoMoreTabStops of the site of the presentation source when no stop is left.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationSinkTests
{
    /// <summary>The number of times the sink that starts a round of refusals is asked: when it is first reached and when the round returns to it.</summary>
    private const int RoundTrips = 2;

    /// <summary>The column of the second button of a row.</summary>
    private const double SecondColumn = 100;

    /// <summary>Clears focus before and after a test, which share the keyboard state of the thread.</summary>
    [Before(Test)]
    [After(Test)]
    public void ClearFocus() => _ = Keyboard.Focus(null);

    /// <summary>Navigate of WPF: Tab onto a sink that is the next stop calls TabInto with a request for its first stop, and the sink takes focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabCallsTabIntoWithFirstForASinkThatIsTheNextStop()
    {
        var fixture = new Fixture(tabInto: true);
        _ = fixture.Before.Focus();

        var key = Press(Key.Tab);

        await Assert.That(fixture.Sink.Requests.Count).IsEqualTo(1);
        await Assert.That(fixture.Sink.Requests[0].FocusNavigationDirection).IsEqualTo(FocusNavigationDirection.First);
        await Assert.That(key.Handled).IsTrue();
        await Assert.That(fixture.After.IsKeyboardFocused).IsFalse();
    }

    /// <summary>Navigate of WPF: Shift+Tab onto a sink calls TabInto with a request for its last stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftTabCallsTabIntoWithLastForASinkThatIsThePreviousStop()
    {
        var fixture = new Fixture(tabInto: true);
        _ = fixture.After.Focus();

        _ = Press(Key.Tab, ModifierKeys.Shift);

        await Assert.That(fixture.Sink.Requests.Count).IsEqualTo(1);
        await Assert.That(fixture.Sink.Requests[0].FocusNavigationDirection).IsEqualTo(FocusNavigationDirection.Last);
    }

    /// <summary>Navigate of WPF: a sink that takes no focus is skipped and the stop behind it takes focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASinkThatTakesNoFocusIsSkippedToTheNextStop()
    {
        var fixture = new Fixture(tabInto: false);
        _ = fixture.Before.Focus();

        var key = Press(Key.Tab);

        await Assert.That(fixture.Sink.Requests.Count).IsEqualTo(1);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(fixture.After);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>Navigate of WPF: a directional move onto a sink calls TabInto with the same direction and a wrapped request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyCallsTabIntoWithAWrappedRequestForASinkInItsDirection()
    {
        var canvas = new Canvas();
        var left = Place(canvas, 0, 0);
        var sink = new FakeSinkElement(tabInto: true) { Width = ButtonWidth, Height = ButtonHeight };
        Canvas.SetLeft(sink, SecondColumn);
        _ = canvas.Children.Add(sink);
        _ = Arrange(canvas);
        _ = left.Focus();

        var key = Press(Key.Right);

        await Assert.That(sink.Requests.Count).IsEqualTo(1);
        await Assert.That(sink.Requests[0].FocusNavigationDirection).IsEqualTo(FocusNavigationDirection.Right);
        await Assert.That(sink.Requests[0].Wrapped).IsTrue();
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>Navigate of WPF: when every sink refuses, the search goes round and ends at the sink it started from, it does not loop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SinksThatRefuseEndTheRoundAtTheFirstOneTried()
    {
        var panel = new StackPanel();
        var first = new FakeSinkElement(tabInto: false) { Width = ButtonWidth, Height = ButtonHeight };
        var second = new FakeSinkElement(tabInto: false) { Width = ButtonWidth, Height = ButtonHeight };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        _ = Arrange(panel);
        _ = first.Focus();

        var key = Press(Key.Tab);

        await Assert.That(first.Requests.Count).IsEqualTo(1);
        await Assert.That(second.Requests.Count).IsEqualTo(RoundTrips);
        await Assert.That(key.Handled).IsFalse();
    }

    /// <summary>Navigate of WPF: at the end of the tab order the site of the presentation source is asked first, and focus stays when it takes the request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabPastTheLastStopAsksTheSiteOfThePresentationSource()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var last = Stack(panel);
        _ = Arrange(panel);
        using var source = new FakeSource(panel, takeFocus: true);
        _ = last.Focus();

        var key = Press(Key.Tab);

        await Assert.That(source.Site.Requests.Count).IsEqualTo(1);
        await Assert.That(source.Site.Requests[0].FocusNavigationDirection).IsEqualTo(FocusNavigationDirection.Next);
        await Assert.That(key.Handled).IsTrue();
        await Assert.That(first.IsKeyboardFocused).IsFalse();
    }

    /// <summary>Navigate of WPF: when the site takes no focus, Tab wraps around to the first stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabWrapsAroundWhenTheSiteTakesNoFocus()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var last = Stack(panel);
        _ = Arrange(panel);
        using var source = new FakeSource(panel, takeFocus: false);
        _ = last.Focus();

        _ = Press(Key.Tab);

        await Assert.That(source.Site.Requests.Count).IsEqualTo(1);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(first);
    }

    /// <summary>Navigate of WPF: the site is not asked while a stop is left in the tab order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabBeforeTheLastStopDoesNotAskTheSite()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var last = Stack(panel);
        _ = Arrange(panel);
        using var source = new FakeSource(panel, takeFocus: true);
        _ = first.Focus();

        _ = Press(Key.Tab);

        await Assert.That(source.Site.Requests.Count).IsEqualTo(0);
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(last);
    }

    /// <summary>ShouldNavigateOutsidePresentationSource of WPF: an arrow key does not leave a container that contains directional navigation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyAtTheEdgeOfAContainedContainerDoesNotAskTheSite()
    {
        var canvas = new Canvas();
        var only = Place(canvas, 0, 0);
        KeyboardNavigation.SetDirectionalNavigation(canvas, KeyboardNavigationMode.Contained);
        _ = Arrange(canvas);
        using var source = new FakeSource(canvas, takeFocus: true);
        _ = only.Focus();

        var key = Press(Key.Right);

        await Assert.That(source.Site.Requests.Count).IsEqualTo(0);
        await Assert.That(key.Handled).IsFalse();
    }

    /// <summary>Navigate of WPF: an arrow key with no element in its direction is offered to the site of the presentation source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyWithNoElementInItsDirectionAsksTheSite()
    {
        var canvas = new Canvas();
        var only = Place(canvas, 0, 0);
        _ = Arrange(canvas);
        using var source = new FakeSource(canvas, takeFocus: true);
        _ = only.Focus();

        var key = Press(Key.Right);

        await Assert.That(source.Site.Requests.Count).IsEqualTo(1);
        await Assert.That(source.Site.Requests[0].FocusNavigationDirection).IsEqualTo(FocusNavigationDirection.Right);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>HwndSource of WPF: TabInto moves focus into the root element, to its first stop for a first request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndSourceTabIntoMovesFocusToTheFirstStopOfItsRoot()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        _ = Stack(panel);
        _ = Arrange(panel);
        using var source = new HwndSource(new HwndSourceParameters("sink") { Width = (int)ButtonWidth, Height = (int)ButtonHeight }) { RootVisual = panel };

        var traversed = ((IKeyboardInputSink)source).TabInto(new(FocusNavigationDirection.First));

        await Assert.That(traversed).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(first);
        await Assert.That(((IKeyboardInputSink)source).HasFocusWithin()).IsTrue();
    }

    /// <summary>HwndSource of WPF: TabInto with a last request moves focus to the last stop of the root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndSourceTabIntoMovesFocusToTheLastStopOfItsRootForALastRequest()
    {
        var panel = new StackPanel();
        _ = Stack(panel);
        var last = Stack(panel);
        _ = Arrange(panel);
        using var source = new HwndSource(new HwndSourceParameters("sink") { Width = (int)ButtonWidth, Height = (int)ButtonHeight }) { RootVisual = panel };

        var traversed = ((IKeyboardInputSink)source).TabInto(new(FocusNavigationDirection.Last));

        await Assert.That(traversed).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(last);
    }

    /// <summary>HwndSource of WPF: HasFocusWithin is true for a nested sink that has focus, and false when focus is elsewhere.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndSourceHasFocusWithinWhenANestedSinkHasIt()
    {
        var panel = new StackPanel();
        _ = Stack(panel);
        _ = Arrange(panel);
        using var source = new HwndSource(new HwndSourceParameters("sink") { Width = (int)ButtonWidth, Height = (int)ButtonHeight }) { RootVisual = panel };
        var nested = new FakeSinkElement(tabInto: true);
        _ = ((IKeyboardInputSink)source).RegisterKeyboardInputSink(nested);
        var before = ((IKeyboardInputSink)source).HasFocusWithin();
        nested.HasFocus = true;
        var after = ((IKeyboardInputSink)source).HasFocusWithin();

        await Assert.That(before).IsFalse();
        await Assert.That(after).IsTrue();
    }

    /// <summary>HwndSourceKeyboardInputSite of WPF: OnNoMoreTabStops of the site of a nested sink element moves focus on from that element, to the stop behind it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSiteOfANestedSinkElementMovesFocusFromTheElementWhenNoStopsAreLeft()
    {
        var panel = new StackPanel();
        var inside = Stack(panel);
        var nested = new FakeSinkElement(tabInto: true) { Width = ButtonWidth, Height = ButtonHeight };
        _ = panel.Children.Add(nested);
        var after = Stack(panel);
        _ = Arrange(panel);
        using var source = new HwndSource(new HwndSourceParameters("sink") { Width = (int)ButtonWidth, Height = (int)ButtonHeight }) { RootVisual = panel };
        var site = ((IKeyboardInputSink)source).RegisterKeyboardInputSink(nested);
        _ = inside.Focus();

        var moved = site.OnNoMoreTabStops(new(FocusNavigationDirection.Next));

        await Assert.That(moved).IsTrue();
        await Assert.That(nested.Requests.Count).IsEqualTo(0);
        await Assert.That(after.IsKeyboardFocused).IsTrue();
    }

    /// <summary>A keyboard input sink that is an element: it records the requests it receives and takes focus or not.</summary>
    private sealed class FakeSinkElement : FrameworkElement, IKeyboardInputSink
    {
        /// <summary>Whether TabInto takes the request.</summary>
        private readonly bool _tabInto;

        /// <summary>Initializes a new instance of the <see cref="FakeSinkElement"/> class.</summary>
        /// <param name="tabInto">Whether TabInto takes the request.</param>
        internal FakeSinkElement(bool tabInto)
        {
            _tabInto = tabInto;
            Focusable = true;
        }

        /// <summary>Gets the requests of TabInto.</summary>
        internal List<TraversalRequest> Requests { get; } = [];

        /// <summary>Gets or sets whether the sink reports that it has focus.</summary>
        internal bool HasFocus { get; set; }

        /// <inheritdoc/>
        IKeyboardInputSite? IKeyboardInputSink.KeyboardInputSite { get; set; }

        /// <inheritdoc/>
        IKeyboardInputSite IKeyboardInputSink.RegisterKeyboardInputSink(IKeyboardInputSink sink) => throw new NotSupportedException();

        /// <inheritdoc/>
        bool IKeyboardInputSink.TranslateAccelerator(ref MSG msg, ModifierKeys modifiers) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.TabInto(TraversalRequest request)
        {
            Requests.Add(request);
            return _tabInto;
        }

        /// <inheritdoc/>
        bool IKeyboardInputSink.OnMnemonic(ref MSG msg, ModifierKeys modifiers) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.TranslateChar(ref MSG msg, ModifierKeys modifiers) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.HasFocusWithin() => HasFocus;
    }

    /// <summary>A site that records the requests that nothing in the presentation source could take.</summary>
    /// <param name="takeFocus">Whether the site takes the requests.</param>
    private sealed class FakeSite(bool takeFocus) : IKeyboardInputSite
    {
        /// <inheritdoc/>
        public IKeyboardInputSink Sink => throw new NotSupportedException();

        /// <summary>Gets the requests the site received.</summary>
        internal List<TraversalRequest> Requests { get; } = [];

        /// <inheritdoc/>
        public void Unregister()
        {
        }

        /// <inheritdoc/>
        public bool OnNoMoreTabStops(TraversalRequest request)
        {
            Requests.Add(request);
            return takeFocus;
        }
    }

    /// <summary>A presentation source that is a keyboard input sink with a site, as a source inside a host is.</summary>
    private sealed class FakeSource : PresentationSource, IKeyboardInputSink, IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="FakeSource"/> class and registers it for a root.</summary>
        /// <param name="root">The root visual.</param>
        /// <param name="takeFocus">Whether the site takes the requests that nothing in the source could take.</param>
        internal FakeSource(Visual root, bool takeFocus)
        {
            Site = new(takeFocus);
            AddSource();
            RootVisual = root;
        }

        /// <summary>Gets the site of the source.</summary>
        internal FakeSite Site { get; }

        /// <inheritdoc/>
        IKeyboardInputSite? IKeyboardInputSink.KeyboardInputSite
        {
            get => Site;
            set => throw new NotSupportedException();
        }

        /// <inheritdoc/>
        public void Dispose() => RemoveSource();

        /// <inheritdoc/>
        IKeyboardInputSite IKeyboardInputSink.RegisterKeyboardInputSink(IKeyboardInputSink sink) => throw new NotSupportedException();

        /// <inheritdoc/>
        bool IKeyboardInputSink.TranslateAccelerator(ref MSG msg, ModifierKeys modifiers) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.TabInto(TraversalRequest request) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.OnMnemonic(ref MSG msg, ModifierKeys modifiers) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.TranslateChar(ref MSG msg, ModifierKeys modifiers) => false;

        /// <inheritdoc/>
        bool IKeyboardInputSink.HasFocusWithin() => false;

        /// <inheritdoc/>
        protected override CompositionTarget GetCompositionTargetCore() => null!;
    }

    /// <summary>Arranges a button, a sink element, and a button.</summary>
    private sealed class Fixture
    {
        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="tabInto">Whether the sink takes focus.</param>
        internal Fixture(bool tabInto)
        {
            var panel = new StackPanel();
            Before = Stack(panel);
            Sink = new(tabInto) { Width = ButtonWidth, Height = ButtonHeight };
            _ = panel.Children.Add(Sink);
            After = Stack(panel);
            _ = Arrange(panel);
        }

        /// <summary>Gets the button before the sink.</summary>
        internal Button Before { get; }

        /// <summary>Gets the sink.</summary>
        internal FakeSinkElement Sink { get; }

        /// <summary>Gets the button after the sink.</summary>
        internal Button After { get; }
    }
}
