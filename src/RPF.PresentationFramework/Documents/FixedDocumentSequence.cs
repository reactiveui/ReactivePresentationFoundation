// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Composes inline fixed documents into one ordered document.</summary>
/// <remarks>
/// Paginates the documents of its references (inline, or loaded from a package, file, application resource or HTTP source),
/// serves dispatcher page requests with cancellation, forwards the child pagination notifications with global page numbers,
/// and navigates to a numbered page or a named element. Content positions are opaque RPF values that identify the child
/// reference and its position; WPF's sequence text pointer is internal, so no caller can tell them apart.
/// The text container, rubber band selector and automation text pattern use the same fixed-document model as
/// <see cref="FixedDocument"/>. See docs/documents/fixed-documents-and-xps.md.
/// </remarks>
[ContentProperty(nameof(References))]
public partial class FixedDocumentSequence : FrameworkContentElement, IDocumentPaginatorSource, IAddChild, IServiceProvider, IFixedNavigate, IUriContext
{
    /// <summary>Identifies the sequence print ticket.</summary>
    public static readonly DependencyProperty PrintTicketProperty = DependencyProperty.RegisterAttached(
        nameof(PrintTicket),
        typeof(object),
        typeof(FixedDocumentSequence),
        new FrameworkPropertyMetadata(null));

    /// <summary>Stores the pending markup reference.</summary>
    private DocumentReference? _partialReference;

    /// <summary>Initializes the WPF focus metadata.</summary>
    static FixedDocumentSequence() => FocusableProperty.OverrideMetadata(typeof(FixedDocumentSequence), new FrameworkPropertyMetadata(true));

    /// <summary>Initializes a new instance of the <see cref="FixedDocumentSequence"/> class.</summary>
    public FixedDocumentSequence()
    {
        References = new();
        References.CollectionChanged += OnReferencesChanged;
        Initialized += OnSequenceInitialized;
    }

    /// <summary>Gets the stable paginator that composes the referenced documents.</summary>
    public DocumentPaginator DocumentPaginator => Paginator;

    /// <summary>Gets the ordered document references.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
#pragma warning disable CS3021 // WPF requires this property metadata, but the assembly is not marked CLS-compliant.
    [CLSCompliant(false)]
    public DocumentReferenceCollection References { get; }
#pragma warning restore CS3021

    /// <summary>Gets or sets the sequence print ticket.</summary>
    public object? PrintTicket { get => GetValue(PrintTicketProperty); set => SetValue(PrintTicketProperty, value); }

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            var snapshot = new DocumentReference[References.Count];
            References.CopyTo(snapshot, 0);
            return snapshot.GetEnumerator();
        }
    }

    /// <inheritdoc/>
    Uri? IUriContext.BaseUri { get => (Uri?)GetValue(BaseUriHelper.BaseUriProperty); set => SetValue(BaseUriHelper.BaseUriProperty, value); }

    /// <summary>Gets the stable paginator after construction completes.</summary>
    private FixedDocumentSequencePaginator Paginator => field ??= new(this);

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
            return TextContainer;
        }

        return serviceType == typeof(FixedTextContainer) ? FixedContainer : null;
    }

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not DocumentReference reference)
        {
            throw new ArgumentException("FixedDocumentSequence children must be DocumentReference instances.", nameof(value));
        }

        if (reference.IsInitialized)
        {
            References.Add(reference);
            return;
        }

        if (_partialReference is not null)
        {
            throw new InvalidOperationException("The previous DocumentReference has not finished initialization.");
        }

        _partialReference = reference;
        reference.Initialized += OnReferenceInitialized;
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("FixedDocumentSequence does not accept text content.");
    }

    /// <inheritdoc/>
    protected override AutomationPeer? OnCreateAutomationPeer() => new DocumentAutomationPeer(this);

    /// <summary>Commits a reference when its markup initialization completes.</summary>
    /// <param name="sender">The reference.</param>
    /// <param name="e">The event data.</param>
    private void OnReferenceInitialized(object? sender, EventArgs e)
    {
        if (!ReferenceEquals(sender, _partialReference))
        {
            return;
        }

        var reference = _partialReference!;
        reference.Initialized -= OnReferenceInitialized;
        _partialReference = null;
        References.Add(reference);
    }

    /// <summary>Attaches the reference to the logical tree and publishes its pages.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The appended reference.</param>
    private void OnReferencesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var reference = (DocumentReference)e.NewItems![0]!;
        AddLogicalChild(reference);
        Paginator.ReferenceAppended(reference);
    }

    /// <summary>Attaches the reference to the logical tree and publishes its pages.</summary>
    /// <param name="sender">The sequence.</param>
    /// <param name="e">The event data.</param>
    private void OnSequenceInitialized(object? sender, EventArgs e)
    {
        Paginator.SequenceInitialized();
        if (Paginator.PageCount <= 0 || Paginator.GetPage(0).Visual is not FixedPage page)
        {
            return;
        }

        Language = page.Language;
    }
}
