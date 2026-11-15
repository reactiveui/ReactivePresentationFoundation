// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Owns and paginates an ordered sequence of fixed pages.</summary>
/// <remarks>
/// Supports inline pagination and opaque page-boundary position lookup. Fixed-text offsets, text services, document
/// automation, hyperlink navigation, and XPS structure loading
/// are not implemented. These omissions prevent full WPF parity.
/// </remarks>
[ContentProperty(nameof(Pages))]
public partial class FixedDocument : FrameworkContentElement, IDocumentPaginatorSource, IAddChild, IServiceProvider, IFixedNavigate, IUriContext
{
    /// <summary>Identifies the document print ticket.</summary>
    public static readonly DependencyProperty PrintTicketProperty = DependencyProperty.RegisterAttached(
        nameof(PrintTicket),
        typeof(object),
        typeof(FixedDocument),
        new FrameworkPropertyMetadata(null));

    /// <summary>Stores a page whose initialization is incomplete.</summary>
    private PageContent? _partialPage;

    /// <summary>Initializes focus metadata.</summary>
    static FixedDocument() => FocusableProperty.OverrideMetadata(typeof(FixedDocument), new FrameworkPropertyMetadata(true));

    /// <summary>Initializes a new instance of the <see cref="FixedDocument"/> class.</summary>
    public FixedDocument()
    {
        Initialized += OnDocumentInitialized;
    }

    /// <summary>Gets the stable document paginator.</summary>
    public DocumentPaginator DocumentPaginator => Paginator;

    /// <summary>Gets the ordered collection of page contents.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public PageContentCollection Pages => field ??= new(this);

    /// <summary>Gets or sets the document print ticket.</summary>
    public object? PrintTicket { get => GetValue(PrintTicketProperty); set => SetValue(PrintTicketProperty, value); }

    /// <summary>Gets or sets the reference that loaded this document from a source part.</summary>
    internal DocumentReference? DocumentReference { get; set; }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => Pages.GetEnumerator();

    /// <inheritdoc/>
    Uri? IUriContext.BaseUri { get => (Uri?)GetValue(BaseUriHelper.BaseUriProperty); set => SetValue(BaseUriHelper.BaseUriProperty, value); }

    /// <summary>Gets the paginator after construction has completed.</summary>
    private FixedDocumentPaginator Paginator => field ??= new(this);

    /// <inheritdoc/>
    object? IServiceProvider.GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        // WPF recognizes only its internal ITextContainer and RubberbandSelector types.
        // Those fixed-text services do not exist in RPF yet; all other types are unknown.
        return null;
    }

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not PageContent content)
        {
            throw new ArgumentException("FixedDocument children must be PageContent instances.", nameof(value));
        }

        if (content.IsInitialized)
        {
            _ = Pages.Add(content);
        }
        else
        {
            if (_partialPage is not null)
            {
                throw new InvalidOperationException("The previous PageContent has not finished initialization.");
            }

            _partialPage = content;
            content.Initialized += OnPageInitialized;
            AddLogicalChild(content);
        }
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("FixedDocument does not accept text content.");
    }

    /// <summary>Publishes pagination notifications after appending a page.</summary>
    /// <param name="index">The appended index.</param>
    internal void OnPageContentAppended(int index) => Paginator.PageAppended(index);

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DocumentAutomationPeer(this);

    /// <summary>Commits a deferred markup page when it finishes initialization.</summary>
    /// <param name="sender">The page content.</param>
    /// <param name="e">The initialization data.</param>
    private void OnPageInitialized(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, _partialPage))
        {
            return;
        }

        var content = _partialPage!;
        content.Initialized -= OnPageInitialized;
        _ = Pages.Add(content);
        _partialPage = null;
    }

    /// <summary>Copies the first page language and publishes completed pagination.</summary>
    /// <param name="sender">The document.</param>
    /// <param name="e">The initialization data.</param>
    private void OnDocumentInitialized(object? sender, EventArgs e)
    {
        NavigateAfterPagination();

        if (Pages.Count > 0 && Paginator.GetPage(0).Visual is FixedPage page)
        {
            Language = page.Language;
        }

        Paginator.DocumentInitialized(e);
    }
}
