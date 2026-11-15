// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that navigation journaling saves and replays <see cref="CustomContentState"/> for <see cref="IProvideCustomContentState"/> content.</summary>
[NotInParallel]
public sealed class NavigationContentStateTests
{
    /// <summary>The journal entry name supplied by the recorded states.</summary>
    private const string StateName = "Saved state";

    /// <summary>Verifies the state of the leaving content is stored in the journal entry with its name.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task LeavingContentStoresItsStateInTheJournalEntry()
    {
        var frame = new Frame();
        var state = new RecordingState();
        var first = new StatefulPage(state);
        _ = frame.Navigate(first);

        _ = frame.Navigate(new Page());

        JournalEntry? entry = null;
        foreach (JournalEntry candidate in frame.BackStack)
        {
            entry = candidate;
        }

        await Assert.That(entry).IsNotNull();
        await Assert.That(ReferenceEquals(entry!.CustomContentState, state)).IsTrue();
        await Assert.That(entry.Name).IsEqualTo(StateName);
        await Assert.That(first.Calls).IsEqualTo(1);
    }

    /// <summary>Verifies the navigating event starts without a state to save, as in WPF.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NavigatingEventStartsWithoutStateToSave()
    {
        var frame = new Frame();
        var page = new StatefulPage(new RecordingState());
        _ = frame.Navigate(page);
        CustomContentState? seen = new RecordingState();
        frame.Navigating += (_, e) => seen = e.ContentStateToSave;

        _ = frame.Navigate(new Page());

        await Assert.That(seen).IsNull();
        await Assert.That(page.Calls).IsEqualTo(1);
    }

    /// <summary>Verifies the navigating handler can replace the state to save.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NavigatingHandlerCanReplaceTheStateToSave()
    {
        var frame = new Frame();
        var provided = new RecordingState();
        var replacement = new RecordingState();
        _ = frame.Navigate(new StatefulPage(provided));
        frame.Navigating += (_, e) => e.ContentStateToSave = replacement;

        _ = frame.Navigate(new Page());
        frame.GoBack();

        await Assert.That(replacement.Replays).IsEqualTo(1);
        await Assert.That(provided.Replays).IsEqualTo(0);
    }

    /// <summary>Verifies going back replays the saved state against the restored content after it is shown.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GoBackReplaysTheStateOnTheRestoredContent()
    {
        var frame = new Frame();
        var state = new RecordingState();
        var first = new StatefulPage(state);
        _ = frame.Navigate(first);
        _ = frame.Navigate(new Page());
        state.Frame = frame;

        frame.GoBack();

        await Assert.That(state.Replays).IsEqualTo(1);
        await Assert.That(state.Mode).IsEqualTo(NavigationMode.Back);
        await Assert.That(ReferenceEquals(state.ContentAtReplay, first)).IsTrue();
        await Assert.That(ReferenceEquals(frame.Content, first)).IsTrue();
        await Assert.That(frame.CanGoForward).IsTrue();
    }

    /// <summary>Verifies going forward replays the state saved when going back.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GoForwardReplaysTheStateSavedWhenGoingBack()
    {
        var frame = new Frame();
        var firstState = new RecordingState();
        var secondState = new RecordingState();
        _ = frame.Navigate(new StatefulPage(firstState));
        var second = new StatefulPage(secondState);
        _ = frame.Navigate(second);
        frame.GoBack();

        frame.GoForward();

        await Assert.That(secondState.Replays).IsEqualTo(1);
        await Assert.That(secondState.Mode).IsEqualTo(NavigationMode.Forward);
        await Assert.That(firstState.Replays).IsEqualTo(1);
        await Assert.That(ReferenceEquals(frame.Content, second)).IsTrue();
    }

    /// <summary>Verifies new navigations and refreshes never replay a state.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task NewNavigationAndRefreshDoNotReplay()
    {
        var frame = new Frame();
        var state = new RecordingState();
        var page = new StatefulPage(state);
        _ = frame.Navigate(page);

        frame.Refresh();
        _ = frame.Navigate(new Page());

        await Assert.That(state.Replays).IsEqualTo(0);
    }

    /// <summary>Verifies content without the interface leaves no state in the journal.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ContentWithoutTheInterfaceStoresNoState()
    {
        var frame = new Frame();
        _ = frame.Navigate(new Page());
        _ = frame.Navigate(new Page());

        JournalEntry? entry = null;
        foreach (JournalEntry candidate in frame.BackStack)
        {
            entry = candidate;
        }

        await Assert.That(entry!.CustomContentState).IsNull();
    }

    /// <summary>Verifies AddBackEntry asks the content for its state when none is given and rejects missing state.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task AddBackEntryUsesTheProviderAndRejectsMissingState()
    {
        var frame = new Frame();
        var state = new RecordingState();
        _ = frame.Navigate(new StatefulPage(state));

        frame.AddBackEntry(null!);
        frame.GoBack();

        await Assert.That(state.Replays).IsEqualTo(1);
        await Assert.That(state.Mode).IsEqualTo(NavigationMode.Back);

        var plain = new Frame();
        _ = plain.Navigate(new Page());
        await Assert.That(() => plain.AddBackEntry(null!)).Throws<InvalidOperationException>();
    }

    /// <summary>A page that provides a fixed content state.</summary>
    /// <param name="state">The state returned by <see cref="GetContentState"/>.</param>
    private sealed class StatefulPage(CustomContentState state) : Page, IProvideCustomContentState
    {
        /// <summary>Gets the number of times the state was requested.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public CustomContentState GetContentState()
        {
            Calls++;
            return state;
        }
    }

    /// <summary>Records replays so tests can observe them.</summary>
    private sealed class RecordingState : CustomContentState
    {
        /// <summary>Gets or sets the frame whose content is captured at replay.</summary>
        public Frame? Frame { get; set; }

        /// <summary>Gets the number of replays.</summary>
        public int Replays { get; private set; }

        /// <summary>Gets the replay mode.</summary>
        public NavigationMode Mode { get; private set; }

        /// <summary>Gets the frame content when the state was replayed.</summary>
        public object? ContentAtReplay { get; private set; }

        /// <inheritdoc/>
        public override string JournalEntryName => StateName;

        /// <inheritdoc/>
        public override void Replay(NavigationService navigationService, NavigationMode mode)
        {
            Replays++;
            Mode = mode;
            ContentAtReplay = Frame?.Content;
        }
    }
}
