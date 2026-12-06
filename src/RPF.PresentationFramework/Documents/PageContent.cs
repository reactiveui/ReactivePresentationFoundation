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
/// Registered package parts load through the validating XPS loader. Application resources (compiled markup first, loose XAML
/// second, through the installed compiled root loader), loose files (including UNC locations) and HTTP(S) addresses load through
/// the restrictive XAML reader or the BAML reader, with the WPF content type selection and exception types. Restrictive parsing
/// blocks MediaElement and WebBrowser by default; the WPF navigation-type switch opts out and trusted types can override the filter.
/// As in serviced WPF 10.0.13, an outer NullReferenceException from the page XAML loader returns null by default; setting the
/// AppContext switch <c>Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock</c> before its first use opts out.
/// The WPF 11.0.0 sources have neither the guard nor the switch, so this one rule is unconfirmed against the 11.0.0 runtime.
/// Stream acquisition and disposal, and wrapped exceptions, are outside this guard; RPF propagates stream disposal failures even
/// when WPF's page loader returns null. HTTP requests carry the default user agent, the cookies and, on Windows, the default
/// credentials for local, intranet and trusted zone hosts; the Windows calls compile but were not run, and the HTTPS runtime is
/// unverified. Registered package streams are disposed on failed conversion and disposal exceptions propagate, where WPF retains the
/// streams on the tested failure paths. HTML and XBAP conversion are not part of the loader. The WPF application-level property and
/// resource inheritance boundary is applied. See docs/fixed-document-sources.md.
/// </remarks>
[ContentProperty(nameof(Child))]
public sealed partial class PageContent : FrameworkElement, IAddChild, IUriContext
{
    /// <summary>Identifies the URI of an external fixed page.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(PageContent),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Stores the inline page.</summary>
    private FixedPage _child;

    /// <summary>The weak identity of the most recently loaded page.</summary>
    private WeakReference<FixedPage> _pageReference;

    /// <summary>Stores named destinations lazily.</summary>
    private LinkTargetCollection _linkTargets;

    /// <summary>Stores the outstanding page request.</summary>
    private PageRequest _request;

    /// <summary>Initializes a new instance of the <see cref="PageContent"/> class.</summary>
    public PageContent() => InheritanceBehavior = InheritanceBehavior.SkipToAppNow;

    /// <summary>Occurs when a page-root request completes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes its named delegate on this event.")]
    [SuppressMessage("Design", "SST2304:Use EventHandler<T>", Justification = "WPF exposes its named delegate on this event.")]
    public event GetPageRootCompletedEventHandler GetPageRootCompleted;

    /// <summary>Gets or sets the URI of an external fixed page.</summary>
    /// <remarks>
    /// Changing the source invalidates the cached result without replacing an inline child or cancelling a pending request.
    /// Inline children take precedence over registered package-backed sources.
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
            _pageReference = null;
            AddLogicalChild(value);
        }
    }

    /// <summary>Gets the inline page of this content, which is null when the page comes from a source.</summary>
    internal FixedPage PageStream => _child;

    /// <inheritdoc/>
    Uri IUriContext.BaseUri
    {
        get => (Uri)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => GetLogicalChildren();

    /// <summary>Returns the inline or registered package-backed page, waiting for a pending request first.</summary>
    /// <param name="forceReload">Whether to bypass the cached page-root result.</param>
    /// <returns>The fixed page, or null when no child or source is supplied.</returns>
    public FixedPage GetPageRoot(bool forceReload)
    {
        _request?.Operation.Wait();
        FixedPage page = forceReload ? null : GetLoadedPage();
        return page ?? LoadPage();
    }

    /// <summary>Requests the inline or registered package-backed page on the owning dispatcher.</summary>
    /// <param name="forceReload">Whether to bypass the cached page-root result.</param>
    [SuppressMessage("Naming", "RCS1047:Remove suffix 'Async' from non-asynchronous method name", Justification = "WPF uses the event-based asynchronous method name.")]
    [SuppressMessage("Naming", "SST1321:Rename to drop Async suffix", Justification = "WPF uses the event-based asynchronous method name.")]
    public void GetPageRootAsync(bool forceReload)
    {
        if (_request is not null)
        {
            return;
        }

        FixedPage page = forceReload ? null : GetLoadedPage();
        if (page is not null)
        {
            GetPageRootCompleted?.Invoke(this, new(page, null, false, null));
            return;
        }

        Uri baseUri = ((IUriContext)this).BaseUri;
        Uri source = ResolveSourceUri();
        if (_child is null && source is null)
        {
            return;
        }

        var request = new PageRequest(_child, baseUri, source);
        _request = request;
        request.Operation = Dispatcher.BeginInvokeOwned(DispatcherPriority.Normal, new Action(() => DispatchRequest(request)));
    }

    /// <summary>Cancels the outstanding page-root request, if any.</summary>
    public void GetPageRootAsyncCancel()
    {
        if (_request is null)
        {
            return;
        }

        _request.Status = PageRequestStatus.Cancelled;
        _request = null;
    }

    /// <summary>Determines whether a designer should serialize the inline page.</summary>
    /// <param name="manager">The designer serialization context.</param>
    /// <returns>Whether a context with no XML writer was supplied.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeChild(XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;

    /// <summary>Determines whether a link target of this page content has the given name.</summary>
    /// <param name="elementID">The element name.</param>
    /// <returns>True when a link target carries the name.</returns>
    internal bool ContainsID(string elementID)
    {
        foreach (LinkTarget item in LinkTargets)
        {
            if (elementID.Equals(item.Name, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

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
    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs _) => ((PageContent)d)._pageReference = null;
}

#nullable restore annotations
