// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Automation.Peers;

namespace System.Windows.Navigation;

/// <summary>A window that navigates between pages and keeps a back and forward history.</summary>
[DefaultEvent(nameof(Navigated))]
[DefaultProperty(nameof(Source))]
[TemplatePart(Name = "PART_NavWinCP", Type = typeof(ContentPresenter))]
[SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares these navigation events with their own delegate types.")]
[SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares these navigation events with their own delegate types.")]
public class NavigationWindow : Window, Markup.IUriContext, INavigatorHost
{
    /// <summary>Identifies the <see cref="BackStack"/> dependency property.</summary>
    public static readonly DependencyProperty BackStackProperty = JournalProperties.Window.BackStack;

    /// <summary>Identifies the <see cref="CanGoBack"/> dependency property.</summary>
    public static readonly DependencyProperty CanGoBackProperty = JournalProperties.Window.CanGoBack;

    /// <summary>Identifies the <see cref="CanGoForward"/> dependency property.</summary>
    public static readonly DependencyProperty CanGoForwardProperty = JournalProperties.Window.CanGoForward;

    /// <summary>Identifies the <see cref="ForwardStack"/> dependency property.</summary>
    public static readonly DependencyProperty ForwardStackProperty = JournalProperties.Window.ForwardStack;

    /// <summary>Identifies the <see cref="SandboxExternalContent"/> dependency property.</summary>
    public static readonly DependencyProperty SandboxExternalContentProperty = DependencyProperty.Register(
        nameof(SandboxExternalContent),
        typeof(bool),
        typeof(NavigationWindow),
        new FrameworkPropertyMetadata(false, OnSandboxExternalContentChanged));

    /// <summary>Identifies the <see cref="ShowsNavigationUI"/> dependency property.</summary>
    public static readonly DependencyProperty ShowsNavigationUIProperty = DependencyProperty.Register(
        nameof(ShowsNavigationUI),
        typeof(bool),
        typeof(NavigationWindow),
        new FrameworkPropertyMetadata(true));

    /// <summary>Identifies the <see cref="Source"/> dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(NavigationWindow),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Stores the navigation service.</summary>
    private readonly NavigationService _service;

    /// <summary>Stores the journal, which the window always owns.</summary>
    private readonly NavigationJournal _journal = new();

    /// <summary>Stores whether the content is being presented by the navigation service.</summary>
    private bool _presenting;

    /// <summary>Stores whether the source is being updated by the navigation service.</summary>
    private bool _updatingSource;

    /// <summary>Initializes static members of the <see cref="NavigationWindow"/> class.</summary>
    static NavigationWindow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(NavigationWindow), new FrameworkPropertyMetadata(typeof(NavigationWindow)));
        ContentProperty.OverrideMetadata(typeof(NavigationWindow), new FrameworkPropertyMetadata(null, null, CoerceContent));
        JournalProperties.RegisterCommands(typeof(NavigationWindow));
    }

    /// <summary>Initializes a new instance of the <see cref="NavigationWindow"/> class.</summary>
    [SuppressMessage("Usage", "SST2403", Justification = "The service and journal handler only store the host reference during construction.")]
    public NavigationWindow()
    {
        _service = new(this);
        _journal.Changed += (_, _) => JournalProperties.Window.Update(this, _journal, true);
    }

    /// <summary>Occurs when navigation to a content fragment begins.</summary>
    public event FragmentNavigationEventHandler FragmentNavigation
    {
        add => _service.FragmentNavigation += value;
        remove => _service.FragmentNavigation -= value;
    }

    /// <summary>Occurs when the target content has been loaded and parsed.</summary>
    public event LoadCompletedEventHandler LoadCompleted
    {
        add => _service.LoadCompleted += value;
        remove => _service.LoadCompleted -= value;
    }

    /// <summary>Occurs when content has been found and navigation to it has started.</summary>
    public event NavigatedEventHandler Navigated
    {
        add => _service.Navigated += value;
        remove => _service.Navigated -= value;
    }

    /// <summary>Occurs when a new navigation is requested.</summary>
    public event NavigatingCancelEventHandler Navigating
    {
        add => _service.Navigating += value;
        remove => _service.Navigating -= value;
    }

    /// <summary>Occurs when an error is raised while navigating.</summary>
    public event NavigationFailedEventHandler NavigationFailed
    {
        add => _service.NavigationFailed += value;
        remove => _service.NavigationFailed -= value;
    }

    /// <summary>Occurs periodically while content is downloaded.</summary>
    public event NavigationProgressEventHandler NavigationProgress
    {
        add => _service.NavigationProgress += value;
        remove => _service.NavigationProgress -= value;
    }

    /// <summary>Occurs when navigation is stopped or canceled.</summary>
    public event NavigationStoppedEventHandler NavigationStopped
    {
        add => _service.NavigationStopped += value;
        remove => _service.NavigationStopped -= value;
    }

    /// <summary>Gets the entries in the back navigation history, nearest first.</summary>
    public IEnumerable BackStack => _journal.Back;

    /// <summary>Gets a value indicating whether a back entry exists.</summary>
    public bool CanGoBack => (bool)GetValue(CanGoBackProperty)!;

    /// <summary>Gets a value indicating whether a forward entry exists.</summary>
    public bool CanGoForward => (bool)GetValue(CanGoForwardProperty)!;

    /// <summary>Gets the URI of the content that is currently presented.</summary>
    public Uri? CurrentSource => _service.CurrentSource;

    /// <summary>Gets the entries in the forward navigation history, nearest first.</summary>
    public IEnumerable ForwardStack => _journal.Forward;

    /// <summary>Gets the navigation service that performs the window's navigation.</summary>
    public NavigationService NavigationService => _service;

    /// <summary>Gets or sets whether external content is sandboxed.</summary>
    public bool SandboxExternalContent
    {
        get => (bool)GetValue(SandboxExternalContentProperty)!;
        set => SetValue(SandboxExternalContentProperty, value);
    }

    /// <summary>Gets or sets whether the navigation chrome is shown.</summary>
    public bool ShowsNavigationUI
    {
        get => (bool)GetValue(ShowsNavigationUIProperty)!;
        set => SetValue(ShowsNavigationUIProperty, value);
    }

    /// <summary>Gets or sets the URI of the content to navigate to.</summary>
    [DefaultValue(null)]
    public Uri? Source
    {
        get => (Uri?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <inheritdoc/>
    Uri? Markup.IUriContext.BaseUri
    {
        get => (Uri?)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <inheritdoc/>
    DependencyObject INavigatorHost.Element => this;

    /// <inheritdoc/>
    NavigationService INavigatorHost.Service => _service;

    /// <inheritdoc/>
    NavigationJournal? INavigatorHost.Journal => _journal;

    /// <inheritdoc/>
    bool INavigatorHost.OwnsJournal => true;

    /// <inheritdoc/>
    Uri? INavigatorHost.BaseUri => ((Markup.IUriContext)this).BaseUri;

    /// <summary>Adds an entry that replays application state when it is navigated to.</summary>
    /// <param name="state">The state to replay.</param>
    public void AddBackEntry(CustomContentState state) => _service.AddBackEntry(state);

    /// <summary>Navigates to the most recent back entry.</summary>
    public void GoBack() => _service.GoBack();

    /// <summary>Navigates to the most recent forward entry.</summary>
    public void GoForward() => _service.GoForward();

    /// <summary>Navigates to a URI or to already loaded content.</summary>
    /// <param name="content">A <see cref="Uri"/> or the content to present.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(object content) => _service.Navigate(content);

    /// <summary>Navigates to a URI or to already loaded content, passing application data.</summary>
    /// <param name="content">A <see cref="Uri"/> or the content to present.</param>
    /// <param name="extraData">The data passed to the navigation events.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(object content, object extraData) => _service.Navigate(content, extraData);

    /// <summary>Navigates to a URI.</summary>
    /// <param name="source">The destination.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(Uri source) => _service.Navigate(source, null, SandboxExternalContent);

    /// <summary>Navigates to a URI, passing application data.</summary>
    /// <param name="source">The destination.</param>
    /// <param name="extraData">The data passed to the navigation events.</param>
    /// <returns><see langword="true"/> when navigation was not canceled.</returns>
    public bool Navigate(Uri source, object extraData) => _service.Navigate(source, extraData, SandboxExternalContent);

    /// <summary>Reloads the current content.</summary>
    public void Refresh() => _service.Refresh();

    /// <summary>Removes the nearest back entry.</summary>
    /// <returns>The removed entry, or null when there is none.</returns>
    public JournalEntry? RemoveBackEntry() => _service.RemoveBackEntry();

    /// <inheritdoc/>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public override bool ShouldSerializeContent() => CurrentSource is null && Content is not null;

    /// <summary>Stops a navigation that is in progress.</summary>
    public void StopLoading() => _service.StopLoading();

    /// <inheritdoc/>
#nullable disable annotations
    protected override void AddChild(object value)
#nullable restore annotations
    {
        if (Content is not null)
        {
            throw new InvalidOperationException("NavigationWindow can contain only one content object.");
        }

        _ = _service.Navigate(value);
    }

    /// <inheritdoc/>
#nullable disable annotations
    protected override void AddText(string text) => AddChild(text);
#nullable restore annotations

    /// <summary>Stops navigation and releases the journal when the window closes.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnClosed(EventArgs e)
    {
        _service.StopLoading();
        _journal.Back.Clear();
        _journal.Forward.Clear();
        base.OnClosed(e);
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new NavigationWindowAutomationPeer(this);

    /// <inheritdoc/>
    void INavigatorHost.PresentContent(object? content)
    {
        _presenting = true;
        try
        {
            SetValue(ContentProperty, content);
        }
        finally
        {
            _presenting = false;
        }
    }

    /// <inheritdoc/>
    void INavigatorHost.OnSourceChanged(Uri? source)
    {
        _updatingSource = true;
        try
        {
            SetValue(SourceProperty, source);
        }
        finally
        {
            _updatingSource = false;
        }

        JournalProperties.Window.Update(this, _journal, true);
    }

    /// <summary>Navigates to content assigned through <see cref="ContentControl.Content"/>.</summary>
    /// <param name="d">The window.</param>
    /// <param name="baseValue">The assigned content.</param>
    /// <returns>The content the window keeps.</returns>
    private static object? CoerceContent(DependencyObject d, object? baseValue)
    {
        var window = (NavigationWindow)d;
        if (window._presenting || ReferenceEquals(baseValue, window._service.Content))
        {
            return baseValue;
        }

        _ = window._service.Navigate(baseValue);
        return window._service.Content;
    }

    /// <summary>Reloads the content when sandboxing is turned on.</summary>
    /// <param name="d">The window.</param>
    /// <param name="e">The change.</param>
    private static void OnSandboxExternalContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
        {
            return;
        }

        ((NavigationWindow)d).Refresh();
    }

    /// <summary>Navigates when <see cref="Source"/> is assigned.</summary>
    /// <param name="d">The window.</param>
    /// <param name="e">The change.</param>
    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var window = (NavigationWindow)d;
        if (window._updatingSource || e.NewValue is not Uri source)
        {
            return;
        }

        _ = window._service.Navigate(source, null, window.SandboxExternalContent);
    }
}
