// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Navigation pipeline of <see cref="NavigationService"/>.</summary>
public sealed partial class NavigationService
{
    /// <summary>Navigates to a journal entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="mode">The history direction.</param>
    internal void NavigateToEntry(JournalEntry entry, NavigationMode mode) =>
        NavigateCore(entry.Source, entry.Content, null, mode, entry);

    /// <summary>Gets the state to replay once the content of a journal entry is presented again.</summary>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The entry being navigated to.</param>
    /// <returns>The state of a back or forward target, otherwise null.</returns>
    private static CustomContentState? GetReplayState(NavigationMode mode, JournalEntry? target) =>
        mode is NavigationMode.Back or NavigationMode.Forward ? target?.CustomContentState : null;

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

    /// <summary>Runs one navigation to completion.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The journal entry being navigated to.</param>
    /// <returns><see langword="true"/> when the navigation completed.</returns>
    private bool NavigateCore(Uri? uri, object? content, object? extraData, NavigationMode mode, JournalEntry? target)
    {
        if (_navigating)
        {
            return false;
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
    /// <returns><see langword="true"/> when the navigation completed.</returns>
    private bool Run(Uri? uri, object? content, object? extraData, NavigationMode mode, JournalEntry? target)
    {
        var element = _host.Element;
        var args = RaiseNavigating(uri, content, extraData, mode, target);
        if (args.Cancel || _stopRequested)
        {
            NavigationStopped?.Invoke(element, new(uri, content, extraData, null, element, true));
            Application.ForwardNavigationStopped(element, new(uri, content, extraData, null, element, true));
            return false;
        }

        if (TryRaiseFragment(uri) || TryReplay(mode, target, args))
        {
            return true;
        }

        if (content is null && uri is not null && !TryLoad(uri, extraData, out content))
        {
            return false;
        }

        CommitJournal(mode, target, args.ContentStateToSave);
        Present(uri, content, extraData, mode, GetReplayState(mode, target));
        return true;
    }

    /// <summary>Raises <see cref="Navigating"/>.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <param name="content">The destination content, when already loaded.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="target">The journal entry being navigated to.</param>
    /// <returns>The event data.</returns>
    private NavigatingCancelEventArgs RaiseNavigating(Uri? uri, object? content, object? extraData, NavigationMode mode, JournalEntry? target)
    {
        var element = _host.Element;
        var args = new NavigatingCancelEventArgs(uri, content, target?.CustomContentState, null, mode, extraData, element);
        Navigating?.Invoke(element, args);
        Application.ForwardNavigating(element, args);
        return args;
    }

    /// <summary>Raises <see cref="FragmentNavigation"/> for a fragment-only URI.</summary>
    /// <param name="uri">The destination URI.</param>
    /// <returns><see langword="true"/> when the URI was a fragment.</returns>
    private bool TryRaiseFragment(Uri? uri)
    {
        if (uri is not { IsAbsoluteUri: false } relative || !relative.OriginalString.StartsWith('#'))
        {
            return false;
        }

        var args = new FragmentNavigationEventArgs(relative.OriginalString[1..], _host.Element);
        FragmentNavigation?.Invoke(_host.Element, args);
        Application.ForwardFragmentNavigation(_host.Element, new(relative.OriginalString[1..], _host.Element));

        // WPF subscribes FixedHyperLink.FragmentHandler for hosted fixed documents; it navigates to the named element last.
        if (args.Handled || _content is not (Documents.FixedDocument or Documents.FixedDocumentSequence))
        {
            return true;
        }

        Documents.FixedHyperLink.FragmentHandler(this, args);
        return true;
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
        RaiseCompletion(_currentSource, _content, null, mode, replay);
        return true;
    }

    /// <summary>Presents content and raises the completion events.</summary>
    /// <param name="uri">The URI of the content.</param>
    /// <param name="content">The content.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="replay">The state saved with the journal entry that is navigated to, replayed after the navigated event.</param>
    private void Present(Uri? uri, object? content, object? extraData, NavigationMode mode, CustomContentState? replay)
    {
        _content = content;
        _currentSource = uri;
        _source = uri;
        _host.PresentContent(content);
        _host.OnSourceChanged(uri);
        RaiseCompletion(uri, content, extraData, mode, replay);
    }

    /// <summary>Raises the navigated event, replays the saved state, starts a page function and raises the load completed event.</summary>
    /// <param name="uri">The URI of the content.</param>
    /// <param name="content">The content.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="mode">The navigation mode.</param>
    /// <param name="replay">The state to replay after the navigated event, or null.</param>
    private void RaiseCompletion(Uri? uri, object? content, object? extraData, NavigationMode mode, CustomContentState? replay)
    {
        var element = _host.Element;
        var completed = new NavigationEventArgs(uri, content, extraData, null, element, true);
        Navigated?.Invoke(element, completed);
        Application.ForwardNavigated(element, completed);
        replay?.Replay(this, mode);
        if (mode == NavigationMode.New && content is PageFunctionBase pageFunction)
        {
            pageFunction.CallStart();
        }

        LoadCompleted?.Invoke(element, completed);
        Application.ForwardLoadCompleted(element, completed);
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
        var entry = new JournalEntry { Source = _currentSource, Service = this, CustomContentState = state };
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

    /// <summary>Loads content for a URI, raising <c>NavigationFailed</c> on error.</summary>
    /// <param name="uri">The URI.</param>
    /// <param name="extraData">The application data.</param>
    /// <param name="content">The loaded content.</param>
    /// <returns><see langword="true"/> when the content was loaded or the failure was handled.</returns>
    private bool TryLoad(Uri uri, object? extraData, out object? content)
    {
        var element = _host.Element;
        try
        {
            content = Load(uri);
            return true;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            var failure = new NavigationFailedEventArgs(uri, extraData, element, null, null, exception);
            NavigationFailed?.Invoke(element, failure);
            Application.ForwardNavigationFailed(element, failure);
            if (!failure.Handled)
            {
                throw;
            }

            content = null;
            return false;
        }
    }

    /// <summary>Loads a loose XAML file.</summary>
    /// <param name="uri">The absolute or base-relative URI.</param>
    /// <returns>The loaded root.</returns>
    private object? Load(Uri uri)
    {
        var baseUri = _host.BaseUri is { IsAbsoluteUri: true } host ? host : new Uri(AppContext.BaseDirectory);
        var resolved = uri.IsAbsoluteUri ? uri : new Uri(baseUri, uri);
        if (!resolved.IsFile || !string.Equals(Path.GetExtension(resolved.LocalPath), ".xaml", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException($"Navigation to '{uri}' is not supported; only loose .xaml files can be loaded.");
        }

        using var stream = File.OpenRead(resolved.LocalPath);
        NavigationProgress?.Invoke(_host.Element, new(uri, stream.Length, stream.Length, _host.Element));
        Application.ForwardNavigationProgress(_host.Element, new(uri, stream.Length, stream.Length, _host.Element));
        return Markup.XamlReader.Load(stream);
    }
}
