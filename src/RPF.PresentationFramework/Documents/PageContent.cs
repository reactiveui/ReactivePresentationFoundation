// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Threading;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Hosts a single fixed page and provides dispatcher-based page-root requests.</summary>
/// <remarks>
/// This foundation supports inline pages and Source cache invalidation. External Source loading and the WPF
/// application-level inheritance boundary are not implemented yet.
/// </remarks>
[ContentProperty(nameof(Child))]
public sealed class PageContent : FrameworkElement, IAddChild, IUriContext
{
    /// <summary>Identifies the URI of an external fixed page.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(PageContent),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Stores the inline page.</summary>
    private FixedPage _child;

    /// <summary>Tracks whether the inline page has been requested.</summary>
    private bool _loaded;

    /// <summary>Stores named destinations lazily.</summary>
    private LinkTargetCollection _linkTargets;

    /// <summary>Stores the outstanding page request.</summary>
    private PageRequest _request;

    /// <summary>Occurs when a page-root request completes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes its named delegate on this event.")]
    [SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "WPF exposes its named delegate on this event.")]
    public event GetPageRootCompletedEventHandler GetPageRootCompleted;

    /// <summary>Gets or sets the URI of an external fixed page.</summary>
    /// <remarks>
    /// Changing the source invalidates the cached result without replacing an inline child or cancelling a pending request.
    /// Inline children take precedence; external loading is not implemented.
    /// </remarks>
    public Uri Source { get => (Uri)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    /// <summary>Gets the collection of named page destinations.</summary>
    public LinkTargetCollection LinkTargets => _linkTargets ??= new();

    /// <summary>Gets or sets the single inline page.</summary>
    [DefaultValue(null)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public FixedPage Child
    {
        get => _child;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_child is not null)
            {
                throw new InvalidOperationException("PageContent can contain only one FixedPage.");
            }

            _child = value;
            _loaded = false;
            AddLogicalChild(value);
        }
    }

    /// <inheritdoc/>
    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren =>
        (_child is null ? Array.Empty<FixedPage>() : new[] { _child }).GetEnumerator();

    /// <summary>Returns the inline page, waiting for a pending request first.</summary>
    /// <param name="forceReload">Whether to bypass the cached page-root result.</param>
    /// <returns>The inline page, or null when none has been supplied.</returns>
    public FixedPage GetPageRoot(bool forceReload)
    {
        _request?.Operation.Wait();
        if (_child is null && Source is not null)
        {
            throw new NotSupportedException("Loading external pages through PageContent.Source is not implemented.");
        }

        if (forceReload || !_loaded)
        {
            _loaded = _child is not null;
        }

        return _child;
    }

    /// <summary>Requests the inline page on the owning dispatcher.</summary>
    /// <param name="forceReload">Whether to bypass the cached page-root result.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF uses the event-based asynchronous method name.")]
    [SuppressMessage("Naming", "SST1321:Rename to drop Async suffix", Justification = "WPF uses the event-based asynchronous method name.")]
    public void GetPageRootAsync(bool forceReload)
    {
        if (_request is not null)
        {
            return;
        }

        if (!forceReload && _loaded)
        {
            GetPageRootCompleted?.Invoke(this, new(_child, null, false, null));
            return;
        }

        if (_child is null)
        {
            if (Source is not null)
            {
                throw new NotSupportedException("Loading external pages through PageContent.Source is not implemented.");
            }

            return;
        }

        var request = new PageRequest(_child);
        _request = request;
        request.Operation = Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() => CompleteRequest(request)));
    }

    /// <summary>Cancels the outstanding page-root request, if any.</summary>
    public void GetPageRootAsyncCancel()
    {
        if (_request is null)
        {
            return;
        }

        _request.Cancelled = true;
        _request = null;
    }

    /// <summary>Determines whether a designer should serialize the inline page.</summary>
    /// <param name="manager">The designer serialization context.</param>
    /// <returns>Whether a context with no XML writer was supplied.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeChild(XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not FixedPage page)
        {
            throw new ArgumentException("PageContent children must be FixedPage instances.", nameof(value));
        }

        Child = page;
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("PageContent does not accept text content.");
    }

    /// <summary>Invalidates only the cached page result when the effective source reference changes.</summary>
    /// <param name="d">The page content.</param>
    /// <param name="_">The source change.</param>
    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs _) => ((PageContent)d)._loaded = false;

    /// <summary>Publishes a queued request after releasing its outstanding state.</summary>
    /// <param name="request">The queued request.</param>
    private void CompleteRequest(PageRequest request)
    {
        if (ReferenceEquals(_request, request) && !request.Cancelled)
        {
            _loaded = true;
        }

        _request = null;
        GetPageRootCompleted?.Invoke(this, new(request.Cancelled ? null : request.Page, null, request.Cancelled, null));
    }

    /// <summary>Retains immutable page identity and mutable request cancellation.</summary>
    /// <param name="page">The inline page captured when the request starts.</param>
    private sealed class PageRequest(FixedPage page)
    {
        /// <summary>Gets the captured page.</summary>
        internal FixedPage Page { get; } = page;

        /// <summary>Gets or sets the queued dispatcher operation.</summary>
        internal DispatcherOperation Operation { get; set; }

        /// <summary>Gets or sets whether cancellation was requested.</summary>
        internal bool Cancelled { get; set; }
    }
}

#nullable restore annotations
