// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Owns and paginates an ordered sequence of fixed pages.</summary>
/// <remarks>
/// Supports inline pagination, opaque page-boundary position lookup, and the text of the pages for selection and search in a viewer.
/// The text is read in markup order; WPF infers the reading order from the layout.
/// The DocumentStructure part of a package is validated and the StoryFragments part of each page orders and divides its text.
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

    /// <summary>Gets a value indicating whether the package of the document holds a DocumentStructure part for it.</summary>
    internal bool HasExplicitStructure { get; private set; }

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

        // WPF answers its internal ITextContainer and RubberbandSelector types; RPF answers its fixed text container and the rubber band selector.
        if (serviceType == typeof(RubberbandSelector))
        {
            return Rubberband;
        }

        if (serviceType == typeof(ITextContainer))
        {
            return FixedContainer;
        }

        return serviceType == typeof(FixedTextContainer) ? FixedContainer : null;
    }

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not PageContent content)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(PageContent)}'.", nameof(value));
        }

        if (content.IsInitialized)
        {
            _ = Pages.Add(content);
        }
        else
        {
            if (_partialPage is not null)
            {
                throw new InvalidOperationException("Cannot add PageContent while previous partial page is still loading.");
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

        throw new ArgumentException($"'{text}' text cannot be added because text is not valid in this element.");
    }

    /// <summary>Validates the DocumentStructure part of the package of the document, when it has one, and records that it has.</summary>
    /// <exception cref="FileFormatException">The part has another content type, or does not fit its schema.</exception>
    internal void ValidateDocStructure() => HasExplicitStructure = FixedStructureParts.ValidateDocumentStructure(BaseUriHelper.GetBaseUri(this));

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

        // The DocumentStructure part is validated, not loaded: the structure of a page comes from its own StoryFragments part.
        ValidateDocStructure();

        if (Pages.Count > 0 && Paginator.GetPage(0).Visual is FixedPage page)
        {
            Language = page.Language;
        }

        Paginator.DocumentInitialized(e);
    }
}
