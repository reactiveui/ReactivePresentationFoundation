// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies frame navigation, the journal and the navigation window.</summary>
[NotInParallel]
public sealed class FrameNavigationTests
{
    /// <summary>The name used for a custom journal entry.</summary>
    private const string EntryName = "State";

    /// <summary>The events raised by two navigations.</summary>
    private const int ExpectedEvents = 6;

    /// <summary>The number of entries in the unified view.</summary>
    private const int UnifiedCount = 3;

    /// <summary>Content navigation journals the leaving content and raises the events in order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigateToContentRecordsJournal()
    {
        var frame = new Frame();
        var raised = new List<string>();
        frame.Navigating += (_, _) => raised.Add("Navigating");
        frame.Navigated += (_, _) => raised.Add("Navigated");
        frame.LoadCompleted += (_, _) => raised.Add("LoadCompleted");
        var first = new Page();
        var second = new Page();

        await Assert.That(frame.Navigate(first)).IsTrue();
        await Assert.That(frame.CanGoBack).IsFalse();
        await Assert.That(frame.Navigate(second)).IsTrue();

        await Assert.That(frame.Content).IsSameReferenceAs(second);
        await Assert.That(frame.CanGoBack).IsTrue();
        await Assert.That(frame.CanGoForward).IsFalse();
        await Assert.That(raised.Count).IsEqualTo(ExpectedEvents);
        await Assert.That(raised[0]).IsEqualTo("Navigating");
        await Assert.That(raised[1]).IsEqualTo("Navigated");
        await Assert.That(raised[2]).IsEqualTo("LoadCompleted");
    }

    /// <summary>Going back restores the earlier content and enables going forward.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GoBackAndForwardMoveBetweenEntries()
    {
        var frame = new Frame();
        var first = new Page();
        var second = new Page();
        _ = frame.Navigate(first);
        _ = frame.Navigate(second);

        frame.GoBack();

        await Assert.That(frame.Content).IsSameReferenceAs(first);
        await Assert.That(frame.CanGoBack).IsFalse();
        await Assert.That(frame.CanGoForward).IsTrue();

        frame.GoForward();

        await Assert.That(frame.Content).IsSameReferenceAs(second);
        await Assert.That(frame.CanGoForward).IsFalse();
    }

    /// <summary>Canceling Navigating keeps the content and raises NavigationStopped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelingNavigatingStopsNavigation()
    {
        var frame = new Frame();
        var first = new Page();
        _ = frame.Navigate(first);
        var stopped = false;
        frame.Navigating += static (_, e) => e.Cancel = true;
        frame.NavigationStopped += (_, _) => stopped = true;

        var result = frame.Navigate(new Page());

        await Assert.That(result).IsFalse();
        await Assert.That(stopped).IsTrue();
        await Assert.That(frame.Content).IsSameReferenceAs(first);
        await Assert.That(frame.CanGoBack).IsFalse();
    }

    /// <summary>A fragment URI raises FragmentNavigation instead of loading content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FragmentNavigationRaisesEvent()
    {
        var frame = new Frame();
        string? fragment = null;
        frame.FragmentNavigation += (_, e) => fragment = e.Fragment;

        Uri target = new("#section", UriKind.Relative);
        _ = frame.Navigate(target);

        await Assert.That(fragment).IsEqualTo("section");
    }

    /// <summary>An unsupported URI raises NavigationFailed and a handler can suppress the exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedNavigationRaisesNavigationFailed()
    {
        var frame = new Frame();
        var failed = false;
        frame.NavigationFailed += (_, e) =>
        {
            failed = true;
            e.Handled = true;
        };

        Uri missing = new("missing.xaml", UriKind.Relative);
        var result = frame.Navigate(missing);

        await Assert.That(result).IsFalse();
        await Assert.That(failed).IsTrue();
        await Assert.That(frame.Content).IsNull();
    }

    /// <summary>AddBackEntry stores custom state that is replayed when going back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomContentStateIsReplayed()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page());
        var state = new RecordingState();

        frame.AddBackEntry(state);
        await Assert.That(frame.CanGoBack).IsTrue();
        frame.GoBack();

        await Assert.That(state.Replayed).IsTrue();
        await Assert.That(state.Mode).IsEqualTo(NavigationMode.Back);
    }

    /// <summary>RemoveBackEntry removes the nearest entry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemoveBackEntryPopsJournal()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page());
        _ = frame.Navigate(new Page());

        var entry = frame.RemoveBackEntry();

        await Assert.That(entry).IsNotNull();
        await Assert.That(frame.CanGoBack).IsFalse();
    }

    /// <summary>A frame that must use its parent journal cannot go back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UsesParentJournalFrameCannotGoBack()
    {
        var frame = new Frame { JournalOwnership = JournalOwnership.UsesParentJournal };

        await Assert.That(() => frame.GoBack()).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>The frame peer reports a document named Frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FramePeerReportsDocument()
    {
        var peer = new FrameAutomationPeer(new Frame());

        await Assert.That(peer.GetClassName()).IsEqualTo("Frame");
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Document);
    }

    /// <summary>The navigation window keeps its own journal and publishes it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NavigationWindowNavigatesAndJournals()
    {
        var window = new NavigationWindow();
        var first = new Page();
        var second = new Page();

        _ = window.Navigate(first);
        _ = window.Navigate(second);

        await Assert.That(window.Content).IsSameReferenceAs(second);
        await Assert.That(window.CanGoBack).IsTrue();
        await Assert.That(window.ShowsNavigationUI).IsTrue();

        window.GoBack();

        await Assert.That(window.Content).IsSameReferenceAs(first);
        await Assert.That(window.CanGoForward).IsTrue();
        await Assert.That(new NavigationWindowAutomationPeer(window).GetClassName()).IsEqualTo("NavigationWindow");
    }

    /// <summary>Page content, title and keep alive are stored and hosted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageStoresContentAndTitle()
    {
        var child = new Border();
        var page = new Page { Content = child, Title = "Home", KeepAlive = true };

        await Assert.That(page.Content).IsSameReferenceAs(child);
        await Assert.That(page.Title).IsEqualTo("Home");
        await Assert.That(page.KeepAlive).IsTrue();
        await Assert.That(() => ((IAddChild)page).AddChild(new Border())).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>A page function returns to the previous page when it completes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageFunctionReturnGoesBack()
    {
        var frame = new Frame();
        var caller = new Page();
        var function = new ReturningFunction { RemoveFromJournal = false };
        string? result = null;
        function.Return += (_, e) => result = e.Result;
        _ = frame.Navigate(caller);
        _ = frame.Navigate(function);

        function.Complete("done");

        await Assert.That(result).IsEqualTo("done");
        await Assert.That(frame.Content).IsSameReferenceAs(caller);
        await Assert.That(function.Started).IsTrue();
    }

    /// <summary>The unified converter lists forward entries, the current page, then back entries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnifiedViewConverterOrdersEntries()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page());
        _ = frame.Navigate(new Page());
        _ = frame.Navigate(new Page());
        frame.GoBack();
        var converter = new JournalEntryUnifiedViewConverter();

        var view = converter.Convert([frame.BackStack, frame.ForwardStack], typeof(object), null, System.Globalization.CultureInfo.InvariantCulture);
        var positions = new List<JournalEntryPosition>();
        foreach (DependencyObject item in (System.Collections.IEnumerable)view)
        {
            positions.Add(JournalEntryUnifiedViewConverter.GetJournalEntryPosition(item));
        }

        await Assert.That(positions.Count).IsEqualTo(UnifiedCount);
        await Assert.That(positions[0]).IsEqualTo(JournalEntryPosition.Forward);
        await Assert.That(positions[1]).IsEqualTo(JournalEntryPosition.Current);
        await Assert.That(positions[2]).IsEqualTo(JournalEntryPosition.Back);
    }

    /// <summary>The list converter exposes at most the limited stack.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListConverterExposesStack()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page());
        _ = frame.Navigate(new Page());
        var converter = new JournalEntryListConverter();

        var view = converter.Convert(frame.BackStack, typeof(object), null, System.Globalization.CultureInfo.InvariantCulture);

        await Assert.That(view).IsNotNull();
    }

    /// <summary>Activating a hyperlink inside a frame navigates to its target when unhandled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HyperlinkNavigatesFrame()
    {
        var frame = new Frame();
        var link = new Hyperlink { NavigateUri = new("#top", UriKind.Relative) };
        var host = new TextBlock();
        host.Inlines.Add(link);
        frame.Content = host;
        var navigating = false;
        frame.Navigating += (_, e) =>
        {
            navigating = true;
            e.Cancel = true;
        };
        link.DoClick();

        await Assert.That(navigating).IsTrue();
    }

    /// <summary>Journal entry attached properties round trip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task JournalEntryAttachedPropertiesRoundTrip()
    {
        var page = new Page();

        JournalEntry.SetName(page, EntryName);
        JournalEntry.SetKeepAlive(page, true);

        await Assert.That(JournalEntry.GetName(page)).IsEqualTo(EntryName);
        await Assert.That(JournalEntry.GetKeepAlive(page)).IsTrue();
    }

    /// <summary>Records replays so tests can observe them.</summary>
    private sealed class RecordingState : CustomContentState
    {
        /// <summary>Gets a value indicating whether the state was replayed.</summary>
        public bool Replayed { get; private set; }

        /// <summary>Gets the replay mode.</summary>
        public NavigationMode Mode { get; private set; }

        /// <inheritdoc/>
        public override string JournalEntryName => EntryName;

        /// <inheritdoc/>
        public override void Replay(NavigationService navigationService, NavigationMode mode)
        {
            Replayed = true;
            Mode = mode;
        }
    }

    /// <summary>A page function that exposes its return operation.</summary>
    private sealed class ReturningFunction : PageFunction<string>
    {
        /// <summary>Gets a value indicating whether Start was called.</summary>
        public bool Started { get; private set; }

        /// <summary>Completes the function with a result.</summary>
        /// <param name="value">The result.</param>
        public void Complete(string value) => OnReturn(new(value));

        /// <inheritdoc/>
        protected override void Start() => Started = true;
    }
}
