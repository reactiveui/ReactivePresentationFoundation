// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>References an explicitly attached fixed document.</summary>
/// <remarks>
/// Inline documents and source invalidation follow WPF. Loading XPS packages, XAML or BAML
/// from Source is not implemented and throws when requested. WPF's inheritance isolation
/// is also unavailable. These limitations prevent full WPF parity.
/// </remarks>
[UsableDuringInitialization(false)]
public sealed class DocumentReference : FrameworkElement, IUriContext
{
    /// <summary>Identifies the URI of an external fixed document.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(DocumentReference),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Stores the explicitly attached document.</summary>
    private FixedDocument? _document;

    /// <summary>Gets or sets the URI of an external fixed document.</summary>
    /// <remarks>Assigning a different URI discards the explicitly attached document.</remarks>
    public Uri? Source
    {
        get => (Uri?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    /// <inheritdoc/>
    Uri? IUriContext.BaseUri
    {
        get => (Uri?)GetValue(BaseUriHelper.BaseUriProperty);
        set => SetValue(BaseUriHelper.BaseUriProperty, value);
    }

    /// <summary>Returns the explicitly attached document, or null when no document or source is supplied.</summary>
    /// <param name="forceReload">Whether to bypass a source-loaded cache; an explicitly attached document always takes precedence.</param>
    /// <returns>The explicitly attached document, or null.</returns>
    /// <exception cref="NotSupportedException">An external source needs to be loaded.</exception>
    public FixedDocument? GetDocument(bool forceReload)
    {
        VerifyAccess();
        var document = _document;
        if (document is null && Source is not null)
        {
            throw new NotSupportedException("DocumentReference source loading requires XPS package validation and XAML/BAML document loading, which are not implemented.");
        }

        if (document is not null)
        {
            // WPF attaches the document to the reference's owner, rather than to the reference.
            if (Parent is FrameworkElement element)
            {
                element.AddLogicalChild(document);
            }
            else if (Parent is FrameworkContentElement content)
            {
                content.AddLogicalChild(document);
            }
        }

        return document;
    }

    /// <summary>Attaches or replaces the inline document, accepting null to clear it.</summary>
    /// <param name="doc">The document to attach, or null.</param>
    public void SetDocument(FixedDocument? doc)
    {
        VerifyAccess();
        _document = doc;
    }

    /// <summary>Discards the explicit attachment when the source changes.</summary>
    /// <param name="d">The reference.</param>
    /// <param name="e">The source transition.</param>
    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (Equals(e.OldValue, e.NewValue))
        {
            return;
        }

        ((DocumentReference)d)._document = null;
    }
}
