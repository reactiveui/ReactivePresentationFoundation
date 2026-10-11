// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Automation.Peers;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Presents content that can be navigated to, with its own or its parent's journal.</summary>
[Markup.ContentProperty(nameof(Content))]
[DefaultProperty(nameof(Source))]
[DefaultEvent(nameof(Navigated))]
[TemplatePart(Name = "PART_FrameCP", Type = typeof(ContentPresenter))]
[SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0 declares these navigation events with their own delegate types.")]
[SuppressMessage("Design", "SST2304", Justification = "WPF 10.0 declares these navigation events with their own delegate types.")]
public class Frame : ContentControl, Markup.IUriContext, INavigatorHost
{
    /// <summary>Identifies the <see cref="BackStack"/> dependency property.</summary>
    public static readonly DependencyProperty BackStackProperty = JournalProperties.Frame.BackStack;

    /// <summary>Identifies the <see cref="CanGoBack"/> dependency property.</summary>
    public static readonly DependencyProperty CanGoBackProperty = JournalProperties.Frame.CanGoBack;

    /// <summary>Identifies the <see cref="CanGoForward"/> dependency property.</summary>
    public static readonly DependencyProperty CanGoForwardProperty = JournalProperties.Frame.CanGoForward;

    /// <summary>Identifies the <see cref="ForwardStack"/> dependency property.</summary>
    public static readonly DependencyProperty ForwardStackProperty = JournalProperties.Frame.ForwardStack;

    /// <summary>Identifies the <see cref="JournalOwnership"/> dependency property.</summary>
    public static readonly DependencyProperty JournalOwnershipProperty = DependencyProperty.Register(
        nameof(JournalOwnership),
        typeof(JournalOwnership),
        typeof(Frame),
        new FrameworkPropertyMetadata(JournalOwnership.Automatic, OnJournalOwnershipChanged));

    /// <summary>Identifies the <see cref="NavigationUIVisibility"/> dependency property.</summary>
    public static readonly DependencyProperty NavigationUIVisibilityProperty = DependencyProperty.Register(
        nameof(NavigationUIVisibility),
        typeof(NavigationUIVisibility),
        typeof(Frame),
        new FrameworkPropertyMetadata(NavigationUIVisibility.Automatic));

    /// <summary>Identifies the <see cref="SandboxExternalContent"/> dependency property.</summary>
    public static readonly DependencyProperty SandboxExternalContentProperty = DependencyProperty.Register(
        nameof(SandboxExternalContent),
        typeof(bool),
        typeof(Frame),
        new FrameworkPropertyMetadata(false, OnSandboxExternalContentChanged));

    /// <summary>Identifies the <see cref="Source"/> dependency property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(Frame),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Stores the navigation service.</summary>
    private readonly NavigationService _service;

    /// <summary>Stores the journal in use, once resolved.</summary>
    private NavigationJournal? _journal;

    /// <summary>Stores whether the journal has been resolved since the last invalidation.</summary>
    private bool _journalResolved;

    /// <summary>Stores whether this frame owns its journal.</summary>
    private bool _ownsJournal;

    /// <summary>Stores whether the content is being presented by the navigation service.</summary>
    private bool _presenting;

    /// <summary>Stores whether the source is being updated by the navigation service.</summary>
    private bool _updatingSource;

    /// <summary>Initializes static members of the <see cref="Frame"/> class.</summary>
    static Frame()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(Frame), new FrameworkPropertyMetadata(typeof(Frame)));
        ContentProperty.OverrideMetadata(typeof(Frame), new FrameworkPropertyMetadata(null, null, CoerceContent));
        JournalProperties.RegisterCommands(typeof(Frame));
    }

    /// <summary>Initializes a new instance of the <see cref="Frame"/> class.</summary>
    [SuppressMessage("Usage", "SST2403", Justification = "The service only stores the host reference during construction.")]
    public Frame() => _service = new(this);

    /// <summary>Occurs when the presented content has been rendered.</summary>
    public event EventHandler? ContentRendered;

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
    public IEnumerable BackStack => (IEnumerable)GetValue(BackStackProperty)!;

    /// <summary>Gets a value indicating whether a back entry exists in the frame's own journal.</summary>
    public bool CanGoBack => (bool)GetValue(CanGoBackProperty)!;

    /// <summary>Gets a value indicating whether a forward entry exists in the frame's own journal.</summary>
    public bool CanGoForward => (bool)GetValue(CanGoForwardProperty)!;

    /// <summary>Gets the URI of the content that is currently presented.</summary>
    public Uri? CurrentSource => _service.CurrentSource;

    /// <summary>Gets the entries in the forward navigation history, nearest first.</summary>
    public IEnumerable ForwardStack => (IEnumerable)GetValue(ForwardStackProperty)!;

    /// <summary>Gets or sets which journal the frame records history in.</summary>
    public JournalOwnership JournalOwnership
    {
        get => (JournalOwnership)GetValue(JournalOwnershipProperty)!;
        set => SetValue(JournalOwnershipProperty, value);
    }

    /// <summary>Gets the navigation service that performs the frame's navigation.</summary>
    public NavigationService NavigationService => _service;

    /// <summary>Gets or sets whether the navigation chrome is shown.</summary>
    public NavigationUIVisibility NavigationUIVisibility
    {
        get => (NavigationUIVisibility)GetValue(NavigationUIVisibilityProperty)!;
        set => SetValue(NavigationUIVisibilityProperty, value);
    }

    /// <summary>Gets or sets whether external content is sandboxed.</summary>
    public bool SandboxExternalContent
    {
        get => (bool)GetValue(SandboxExternalContentProperty)!;
        set => SetValue(SandboxExternalContentProperty, value);
    }

    /// <summary>Gets or sets the URI of the content to navigate to.</summary>
    [Bindable(true)]
    public Uri? Source
    {
        get => (Uri?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <summary>Gets or sets the base URI used to resolve relative sources.</summary>
    protected virtual Uri? BaseUri
    {
        get => (Uri?)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <inheritdoc/>
    Uri? Markup.IUriContext.BaseUri
    {
        get => BaseUri;
        set => BaseUri = value;
    }

    /// <inheritdoc/>
    DependencyObject INavigatorHost.Element => this;

    /// <inheritdoc/>
    NavigationService INavigatorHost.Service => _service;

    /// <inheritdoc/>
    NavigationJournal? INavigatorHost.Journal => ResolveJournal();

    /// <inheritdoc/>
    bool INavigatorHost.OwnsJournal
    {
        get
        {
            _ = ResolveJournal();
            return _ownsJournal;
        }
    }

    /// <inheritdoc/>
    Uri? INavigatorHost.BaseUri => BaseUri;

    /// <summary>Adds an entry that replays application state when it is navigated to.</summary>
    /// <param name="state">The state to replay.</param>
    public void AddBackEntry(CustomContentState state) => _service.AddBackEntry(state);

    /// <summary>Navigates to the most recent back entry.</summary>
    public void GoBack()
    {
        EnsureOwnsJournal();
        _service.GoBack();
    }

    /// <summary>Navigates to the most recent forward entry.</summary>
    public void GoForward()
    {
        EnsureOwnsJournal();
        _service.GoForward();
    }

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
    protected internal override void OnVisualParentChanged(DependencyObject oldParent)
#nullable restore annotations
    {
        base.OnVisualParentChanged(oldParent);
        InvalidateJournal();
    }

    /// <inheritdoc/>
#nullable disable annotations
    protected override void AddChild(object value) =>
        throw new InvalidOperationException("Frame content must be set through Source or Navigate.");

    /// <inheritdoc/>
    protected override void AddText(string text) =>
        throw new InvalidOperationException("Frame content must be set through Source or Navigate.");
#nullable restore annotations

    /// <summary>Raises <see cref="ContentRendered"/>.</summary>
    /// <param name="args">The event data.</param>
    protected virtual void OnContentRendered(EventArgs args) => ContentRendered?.Invoke(this, args);

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new FrameAutomationPeer(this);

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

        _ = Dispatcher.BeginInvoke(DispatcherPriority.Render, () => OnContentRendered(EventArgs.Empty));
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

        JournalProperties.Frame.Update(this, ResolveJournal(), _ownsJournal);
    }

    /// <summary>Navigates to content assigned through <see cref="ContentControl.Content"/>.</summary>
    /// <param name="d">The frame.</param>
    /// <param name="baseValue">The assigned content.</param>
    /// <returns>The content the frame keeps.</returns>
    private static object? CoerceContent(DependencyObject d, object? baseValue)
    {
        var frame = (Frame)d;
        if (frame._presenting || ReferenceEquals(baseValue, frame._service.Content))
        {
            return baseValue;
        }

        _ = frame._service.Navigate(baseValue);
        return frame._service.Content;
    }

    /// <summary>Re-resolves the journal after <see cref="JournalOwnership"/> changes.</summary>
    /// <param name="d">The frame.</param>
    /// <param name="e">The change.</param>
    private static void OnJournalOwnershipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((Frame)d).InvalidateJournal();

    /// <summary>Reloads the content when sandboxing is turned on.</summary>
    /// <param name="d">The frame.</param>
    /// <param name="e">The change.</param>
    private static void OnSandboxExternalContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
        {
            return;
        }

        ((Frame)d).Refresh();
    }

    /// <summary>Navigates when <see cref="Source"/> is assigned.</summary>
    /// <param name="d">The frame.</param>
    /// <param name="e">The change.</param>
    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var frame = (Frame)d;
        if (frame._updatingSource || e.NewValue is not Uri source)
        {
            return;
        }

        _ = frame._service.Navigate(source, null, frame.SandboxExternalContent);
    }

    /// <summary>Throws when the frame does not keep its own history.</summary>
    private void EnsureOwnsJournal()
    {
        _ = ResolveJournal();
        if (_ownsJournal)
        {
            return;
        }

        throw new InvalidOperationException("The frame uses its parent's journal; navigate the parent instead.");
    }

    /// <summary>Forgets the resolved journal so the next use looks it up again.</summary>
    private void InvalidateJournal()
    {
        _journalResolved = false;
        JournalProperties.Frame.Update(this, ResolveJournal(), _ownsJournal);
    }

    /// <summary>Finds the journal according to <see cref="JournalOwnership"/>.</summary>
    /// <returns>The journal, or null when the frame must use a parent journal that does not exist.</returns>
    private NavigationJournal? ResolveJournal()
    {
        if (_journalResolved)
        {
            return _journal;
        }

        _journalResolved = true;
        var ownership = JournalOwnership;
        var parent = ownership == JournalOwnership.OwnsJournal || NavigationService.GetParent(this) is not { } start
            ? null
            : NavigationService.GetNavigationService(start)?.Journal;
        var previous = _journal;
        _ownsJournal = parent is null && ownership != JournalOwnership.UsesParentJournal;
        _journal = parent ?? (_ownsJournal ? previous ?? new NavigationJournal() : null);
        if (!ReferenceEquals(previous, _journal))
        {
            Rewire(previous, _journal);
        }

        return _journal;
    }

    /// <summary>Moves the change subscription between journals.</summary>
    /// <param name="previous">The previous journal.</param>
    /// <param name="current">The new journal.</param>
    private void Rewire(NavigationJournal? previous, NavigationJournal? current)
    {
        previous?.Changed -= OnJournalChanged;
        current?.Changed += OnJournalChanged;
    }

    /// <summary>Republishes the journal state.</summary>
    /// <param name="sender">The journal.</param>
    /// <param name="e">The event data.</param>
    private void OnJournalChanged(object? sender, EventArgs e) => JournalProperties.Frame.Update(this, _journal, _ownsJournal);
}
