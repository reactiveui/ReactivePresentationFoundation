// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.Windows.Navigation;

/// <summary>Navigation pipeline of <see cref="NavigationService"/>.</summary>
public sealed partial class NavigationService
{
    /// <summary>The marker that starts a fragment-only destination.</summary>
    private const char FragmentMarker = '#';

    /// <summary>Navigates to a journal entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="mode">The history direction.</param>
    internal void NavigateToEntry(JournalEntry entry, NavigationMode mode) =>
        NavigateCore(entry.Content is null ? entry.ResolvedSource ?? entry.Source : entry.Source, entry.Content, null, mode, entry);

    /// <summary>Gets the state to replay once the content of a journal entry is presented again.</summary>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The entry being navigated to.</param>
    /// <returns>The state of a back or forward target, otherwise null.</returns>
    private static CustomContentState? GetReplayState(NavigationMode mode, JournalEntry? target) =>
        mode is NavigationMode.Back or NavigationMode.Forward ? target?.CustomContentState : null;

    /// <summary>Gets the absolute URI of a destination including its fragment.</summary>
    /// <param name="target">The destination, or null.</param>
    /// <returns>The URI, or null for no destination.</returns>
    private static Uri? GetResolvedWithFragment(NavigationDestination? target) =>
        target is null || target.Fragment.Length == 0 ? target?.Resolved : new(target.Resolved.OriginalString + FragmentMarker + target.Fragment);

    /// <summary>Gets whether a destination names only a fragment of the current content.</summary>
    /// <param name="uri">The destination.</param>
    /// <returns><see langword="true"/> for a relative URI that starts with a fragment marker.</returns>
    private static bool IsFragmentOnly(Uri uri) => !uri.IsAbsoluteUri && uri.OriginalString.StartsWith(FragmentMarker);

    /// <summary>Gets whether leaving content is recorded in the journal.</summary>
    /// <param name="content">The leaving content.</param>
    /// <returns>Whether an entry is recorded.</returns>
    private static bool IsJournaled(object content) => content is not PageFunctionBase { RemoveFromJournal: true };

    /// <summary>Removes a navigated-to entry from its stack.</summary>
    /// <param name="stack">The stack.</param>
    /// <param name="target">The entry.</param>
    private static void RemoveTarget(JournalEntryStack stack, JournalEntry? target)
    {
        if (target is null)
        {
            return;
        }

        stack.Remove(target);
    }

    /// <summary>Adds the leaving entry to a stack.</summary>
    /// <param name="stack">The stack.</param>
    /// <param name="leaving">The entry, or null.</param>
    private static void PushLeaving(JournalEntryStack stack, JournalEntry? leaving)
    {
        if (leaving is null)
        {
            return;
        }

        stack.Push(leaving);
    }

    /// <summary>Runs one navigation to completion, or to the point where a web request is pending.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The journal entry being navigated to.</param>
    /// <returns><see langword="true"/> when the navigation completed or is pending.</returns>
    private bool NavigateCore(Uri? uri, object? content, object? extraData, NavigationMode mode, JournalEntry? target)
    {
        if (_navigating)
        {
            return false;
        }

        if (_pending is { } pending)
        {
            CancelPending(pending);
        }

        _navigating = true;
        _stopRequested = false;
        try
        {
            return Run(uri, content, extraData, mode, target);
        }
        finally
        {
            _navigating = false;
        }
    }

    /// <summary>Raises events, loads content, updates the journal and presents the result.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The journal entry being navigated to.</param>
    /// <returns><see langword="true"/> when the navigation completed or is pending.</returns>
    private bool Run(Uri? uri, object? content, object? extraData, NavigationMode mode, JournalEntry? target)
    {
        var destination = ResolveDestination(uri, content);
        var request = destination is { Kind: NavigationDestinationKind.Web } ? CreateRequest(destination) : null;
        var shown = destination?.DisplayUri ?? uri;
        var args = RaiseNavigating(shown, content, extraData, mode, target, request);
        if (args.Cancel || _stopRequested)
        {
            return RaiseStopped(shown, content, extraData);
        }

        if (TryRaiseFragment(uri, destination, mode, args) || TryReplay(mode, target, args))
        {
            return true;
        }

        if (content is null && destination is not null)
        {
            return LoadDestination(new(destination, shown!, request, extraData, mode, target, args.ContentStateToSave));
        }

        CommitJournal(mode, target, args.ContentStateToSave);
        Present(shown, content, extraData, mode, GetReplayState(mode, target), null, null);
        return true;
    }

    /// <summary>Raises <see cref="NavigationStopped"/> for a navigation that was canceled before it loaded content.</summary>
    /// <param name="shown">The URI shown to the application.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <param name="extraData">The application data.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    private bool RaiseStopped(Uri? shown, object? content, object? extraData)
    {
        var element = _host.Element;
        NavigationStopped?.Invoke(element, new(shown, content, extraData, null, element, true));
        Application.ForwardNavigationStopped(element, new(shown, content, extraData, null, element, true));
        return false;
    }

    /// <summary>Resolves a destination against the base URI of the navigator.</summary>
    /// <param name="uri">The destination.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <returns>The resolved destination, or null for loaded content and fragment-only destinations.</returns>
    private NavigationDestination? ResolveDestination(Uri? uri, object? content) =>
        content is null && uri is not null && !IsFragmentOnly(uri) ? NavigationDestination.Resolve(uri, _host.BaseUri) : null;

    /// <summary>Raises <see cref="Navigating"/>.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The journal entry being navigated to.</param>
    /// <param name="request">The web request that fetches the destination, or null.</param>
    /// <returns>The event data.</returns>
    private NavigatingCancelEventArgs RaiseNavigating(Uri? uri, object? content, object? extraData, NavigationMode mode, JournalEntry? target, WebRequest? request)
    {
        var element = _host.Element;
        var args = new NavigatingCancelEventArgs(uri, content, target?.CustomContentState, null, mode, extraData, element) { WebRequest = request };
        Navigating?.Invoke(element, args);
        Application.ForwardNavigating(element, args);
        return args;
    }

    /// <summary>Raises <see cref="FragmentNavigation"/> for a fragment-only destination or a fragment of the content that is already presented.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="destination">The resolved destination, or null for a fragment-only URI or content.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="args">The navigating event data.</param>
    /// <returns><see langword="true"/> when the destination was a fragment of the current content.</returns>
    private bool TryRaiseFragment(Uri? uri, NavigationDestination? destination, NavigationMode mode, NavigatingCancelEventArgs args)
    {
        var fragment = GetCurrentContentFragment(uri, destination);
        if (fragment is null)
        {
            return false;
        }

        if (RaiseFragment(fragment) && mode == NavigationMode.New)
        {
            CommitJournal(mode, null, args.ContentStateToSave);
            _currentSource = destination?.DisplayUri ?? uri;
            _source = _currentSource;
            _currentResolved = GetResolvedWithFragment(destination) ?? _currentResolved;
        }

        RaiseCompletion(_currentSource, _content, null, mode, null, null);
        return true;
    }

    /// <summary>Gets the fragment of a destination that names the content that is already presented.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="destination">The resolved destination, or null.</param>
    /// <returns>The fragment, or null when the destination is another document.</returns>
    private string? GetCurrentContentFragment(Uri? uri, NavigationDestination? destination)
    {
        if (uri is not null && IsFragmentOnly(uri))
        {
            return uri.OriginalString[1..];
        }

        return destination is { Fragment.Length: > 0 } && _currentTarget is { } current && destination.IsSameDocument(current)
            ? destination.Fragment
            : null;
    }

    /// <summary>Replays custom content state for an entry whose content is still presented.</summary>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The journal entry being navigated to.</param>
    /// <param name="args">The navigating event data.</param>
    /// <returns><see langword="true"/> when the state was replayed.</returns>
    private bool TryReplay(NavigationMode mode, JournalEntry? target, NavigatingCancelEventArgs args)
    {
        if (target?.CustomContentState is not { } replay || !ReferenceEquals(target.Content, _content))
        {
            return false;
        }

        CommitJournal(mode, target, args.ContentStateToSave);
        RaiseCompletion(_currentSource, _content, null, mode, replay, null);
        return true;
    }

    /// <summary>Presents content and raises the completion events.</summary>
    /// <param name="uri">The URI of the content.</param>
    /// <param name="content">The content.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="replay">The state saved with the journal entry that is navigated to, replayed after the navigated event.</param>
    /// <param name="target">The resolved destination, or null for content that was not loaded from a URI.</param>
    /// <param name="response">The response that delivered the content, or null.</param>
    private void Present(Uri? uri, object? content, object? extraData, NavigationMode mode, CustomContentState? replay, NavigationDestination? target, WebResponse? response)
    {
        _content = content;
        _currentSource = uri;
        _source = uri;
        _currentTarget = target;
        _currentResolved = GetResolvedWithFragment(target);
        _host.PresentContent(content);
        _host.OnSourceChanged(uri);
        RaiseCompletion(uri, content, extraData, mode, replay, response);
        RaiseLoadedFragment(target);
    }

    /// <summary>Raises <see cref="FragmentNavigation"/> for the fragment of a destination that has just been loaded.</summary>
    /// <param name="target">The loaded destination, or null.</param>
    private void RaiseLoadedFragment(NavigationDestination? target)
    {
        if (target is not { Fragment.Length: > 0 })
        {
            return;
        }

        _ = RaiseFragment(target.Fragment);
    }

    /// <summary>Raises <see cref="FragmentNavigation"/> and lets a hosted fixed document navigate to the named element.</summary>
    /// <param name="fragment">The fragment without its marker.</param>
    /// <returns><see langword="true"/> when the navigation was handled.</returns>
    private bool RaiseFragment(string fragment)
    {
        var element = _host.Element;
        var raised = new FragmentNavigationEventArgs(fragment, element);
        FragmentNavigation?.Invoke(element, raised);
        Application.ForwardFragmentNavigation(element, new(fragment, element));

        // WPF subscribes FixedHyperLink.FragmentHandler for hosted fixed documents; it navigates to the named element last.
        if (!raised.Handled && _content is Documents.FixedDocument or Documents.FixedDocumentSequence)
        {
            Documents.FixedHyperLink.FragmentHandler(this, raised);
        }

        return raised.Handled;
    }

    /// <summary>Raises the navigated event, replays the saved state, starts a page function and raises the load completed event.</summary>
    /// <param name="uri">The URI of the content.</param>
    /// <param name="content">The content.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="replay">The state to replay after the navigated event, or null.</param>
    /// <param name="response">The response that delivered the content, closed once the load completed event was raised, or null.</param>
    private void RaiseCompletion(Uri? uri, object? content, object? extraData, NavigationMode mode, CustomContentState? replay, WebResponse? response)
    {
        var element = _host.Element;
        var completed = new NavigationEventArgs(uri, content, extraData, response, element, true);
        Navigated?.Invoke(element, completed);
        Application.ForwardNavigated(element, completed);
        replay?.Replay(this, mode);
        if (mode == NavigationMode.New && content is PageFunctionBase pageFunction)
        {
            pageFunction.CallStart();
        }

        LoadCompleted?.Invoke(element, completed);
        Application.ForwardLoadCompleted(element, completed);
        response?.Close();
    }

    /// <summary>Moves the leaving content between the history stacks.</summary>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The entry being navigated to.</param>
    /// <param name="stateToSave">The state saved for the leaving content.</param>
    private void CommitJournal(NavigationMode mode, JournalEntry? target, CustomContentState? stateToSave)
    {
        if (Journal is not { } journal || mode == NavigationMode.Refresh)
        {
            return;
        }

        var leaving = _content is not null && IsJournaled(_content) ? CreateEntry(stateToSave ?? (_content as IProvideCustomContentState)?.GetContentState()) : null;
        if (mode == NavigationMode.Back)
        {
            RemoveTarget(journal.Back, target);
            PushLeaving(journal.Forward, leaving);
            return;
        }

        if (mode == NavigationMode.Forward)
        {
            RemoveTarget(journal.Forward, target);
            PushLeaving(journal.Back, leaving);
            return;
        }

        PushLeaving(journal.Back, leaving);
        journal.Forward.Clear();
    }

    /// <summary>Creates a journal entry for the current content.</summary>
    /// <param name="state">The custom state, if any.</param>
    /// <returns>The entry.</returns>
    private JournalEntry CreateEntry(CustomContentState? state)
    {
        var entry = new JournalEntry { Source = _currentSource, ResolvedSource = _currentResolved, Service = this, CustomContentState = state };
        var name = state?.JournalEntryName;
        if (_content is DependencyObject element)
        {
            name = string.IsNullOrEmpty(name) ? JournalEntry.GetName(element) : name;
            if (_currentSource is null || JournalEntry.GetKeepAlive(element))
            {
                entry.Content = _content;
            }
        }
        else if (_currentSource is null)
        {
            entry.Content = _content;
        }

        entry.Name = string.IsNullOrEmpty(name) ? _currentSource?.OriginalString ?? string.Empty : name;
        return entry;
    }
}
