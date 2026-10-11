// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Input;
using FrameControl = System.Windows.Controls.Frame;

namespace System.Windows.Navigation;

/// <summary>Owns the read-only journal dependency properties registered for one navigator type.</summary>
internal sealed class JournalProperties
{
    /// <summary>Gets the properties registered for <see cref="FrameControl"/>.</summary>
    internal static readonly JournalProperties Frame = new(typeof(FrameControl));

    /// <summary>Gets the properties registered for <see cref="NavigationWindow"/>.</summary>
    internal static readonly JournalProperties Window = new(typeof(NavigationWindow));

    /// <summary>Stores the back stack key.</summary>
    private readonly DependencyPropertyKey _backStack;

    /// <summary>Stores the forward stack key.</summary>
    private readonly DependencyPropertyKey _forwardStack;

    /// <summary>Stores the can-go-back key.</summary>
    private readonly DependencyPropertyKey _canGoBack;

    /// <summary>Stores the can-go-forward key.</summary>
    private readonly DependencyPropertyKey _canGoForward;

    /// <summary>Initializes a new instance of the <see cref="JournalProperties"/> class.</summary>
    /// <param name="owner">The navigator type.</param>
    private JournalProperties(Type owner)
    {
        _backStack = DependencyProperty.RegisterReadOnly(nameof(BackStack), typeof(IEnumerable), owner, new((object?)null));
        _forwardStack = DependencyProperty.RegisterReadOnly(nameof(ForwardStack), typeof(IEnumerable), owner, new((object?)null));
        _canGoBack = DependencyProperty.RegisterReadOnly(nameof(CanGoBack), typeof(bool), owner, new(false));
        _canGoForward = DependencyProperty.RegisterReadOnly(nameof(CanGoForward), typeof(bool), owner, new(false));
    }

    /// <summary>Gets the back stack property.</summary>
    internal DependencyProperty BackStack => _backStack.DependencyProperty;

    /// <summary>Gets the forward stack property.</summary>
    internal DependencyProperty ForwardStack => _forwardStack.DependencyProperty;

    /// <summary>Gets the can-go-back property.</summary>
    internal DependencyProperty CanGoBack => _canGoBack.DependencyProperty;

    /// <summary>Gets the can-go-forward property.</summary>
    internal DependencyProperty CanGoForward => _canGoForward.DependencyProperty;

    /// <summary>Registers the browse commands handled by a navigator type.</summary>
    /// <param name="owner">The navigator type.</param>
    internal static void RegisterCommands(Type owner)
    {
        Register(owner, NavigationCommands.BrowseBack, static (s, _) => Host(s).Service.GoBack(), static (s, e) => e.CanExecute = Host(s) is { OwnsJournal: true, Service.CanGoBack: true });
        Register(owner, NavigationCommands.BrowseForward, static (s, _) => Host(s).Service.GoForward(), static (s, e) => e.CanExecute = Host(s) is { OwnsJournal: true, Service.CanGoForward: true });
        Register(owner, NavigationCommands.Refresh, static (s, _) => Host(s).Service.Refresh(), static (s, e) => e.CanExecute = Host(s).Service.Content is not null);
        Register(owner, NavigationCommands.BrowseStop, static (s, _) => Host(s).Service.StopLoading(), static (_, e) => e.CanExecute = true);
        Register(owner, NavigationCommands.NavigateJournal, static (s, e) => NavigateJournal(Host(s), e.Parameter), static (_, e) => e.CanExecute = true);
    }

    /// <summary>Publishes the journal state to the navigator's dependency properties.</summary>
    /// <param name="owner">The navigator element.</param>
    /// <param name="journal">The journal in use.</param>
    /// <param name="owns">Whether the navigator owns the journal.</param>
    internal void Update(DependencyObject owner, NavigationJournal? journal, bool owns)
    {
        owner.SetValue(_backStack, owns ? journal?.Back : null);
        owner.SetValue(_forwardStack, owns ? journal?.Forward : null);
        owner.SetValue(_canGoBack, owns && journal?.Back.Count > 0);
        owner.SetValue(_canGoForward, owns && journal?.Forward.Count > 0);
    }

    /// <summary>Registers one class command binding.</summary>
    /// <param name="owner">The navigator type.</param>
    /// <param name="command">The command.</param>
    /// <param name="executed">The execute handler.</param>
    /// <param name="canExecute">The can-execute handler.</param>
    private static void Register(Type owner, ICommand command, ExecutedRoutedEventHandler executed, CanExecuteRoutedEventHandler canExecute) =>
        CommandManager.RegisterClassCommandBinding(owner, new(command, executed, canExecute));

    /// <summary>Gets the navigator that received a command.</summary>
    /// <param name="sender">The command target.</param>
    /// <returns>The navigator.</returns>
    private static INavigatorHost Host(object sender) => (INavigatorHost)sender;

    /// <summary>Navigates to a journal entry in either direction.</summary>
    /// <param name="host">The navigator.</param>
    /// <param name="parameter">The element of the entry, as the menu item of the navigation bar sends it with the entry as its data context, or the entry itself.</param>
    private static void NavigateJournal(INavigatorHost host, object? parameter)
    {
        var entry = parameter as JournalEntry ?? (parameter as FrameworkElement)?.DataContext as JournalEntry;
        if (entry is null || host.Service.Journal is not { } journal)
        {
            return;
        }

        if (!journal.Back.Contains(entry) && !journal.Forward.Contains(entry))
        {
            return;
        }

        var mode = journal.Back.Contains(entry) ? NavigationMode.Back : NavigationMode.Forward;
        (entry.Service ?? host.Service).NavigateToEntry(entry, mode);
    }
}
