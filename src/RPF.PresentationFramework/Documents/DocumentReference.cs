// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, DocumentReference.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>References an inline or registered package-backed fixed document.</summary>
/// <remarks>
/// Registered sources use schema validation and restrictive object construction. Loose filesystem and basic
/// HTTP XAML sources use generic restrictive parsing, including filesystem-supported UNC locations.
/// Restrictive and normal dictionaries support registered package, loose filesystem and HTTP(S) XAML sources,
/// including nested dictionary sources subject to package boundaries. Restrictive parsing blocks implicitly allowed
/// MediaElement types by default; trusted types can override the filter and the WPF navigation-type compatibility switch
/// can opt out. Other navigation-type implementations and restrictive URI filtering remain incomplete. The application-level inheritance boundary is applied.
/// HTTPS runtime behavior is unverified; WPF HTTP authentication, cookies, user agent and zone-based default credentials
/// remain incomplete. Registered package streams are disposed on failed conversion, and disposal exceptions
/// propagate; WPF retains streams on the tested failure paths. Application-resource BAML decoding and HTML/XBAP conversion remain
/// incomplete. BAML and other document source transports are unsupported.
/// </remarks>
[UsableDuringInitialization(false)]
public sealed partial class DocumentReference : FrameworkElement, IUriContext
{
    /// <summary>Identifies the URI of an external fixed document.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source),
        typeof(Uri),
        typeof(DocumentReference),
        new FrameworkPropertyMetadata(null, OnSourceChanged));

    /// <summary>Stores the explicitly attached document.</summary>
    private FixedDocument? _document;

    /// <summary>The strong identity of the most recently source-loaded document.</summary>
    private FixedDocument? _documentIdentity;

    /// <summary>Initializes a new instance of the <see cref="DocumentReference"/> class.</summary>
    public DocumentReference() => InheritanceBehavior = InheritanceBehavior.SkipToAppNow;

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

    /// <summary>Gets the source-loaded identity without triggering loading.</summary>
    internal FixedDocument? CurrentlyLoadedDoc => _documentIdentity;

    /// <summary>Returns the inline or source-loaded document, or null when neither is supplied.</summary>
    /// <param name="forceReload">Whether to bypass a source-loaded cache; an explicitly attached document always takes precedence.</param>
    /// <returns>The fixed document, or null.</returns>
    public FixedDocument? GetDocument(bool forceReload)
    {
        VerifyAccess();
        var document = _document;
        if (document is null)
        {
            document = forceReload ? null : _documentIdentity;
            if (document is null && LoadDocument() is { } loaded)
            {
                _documentIdentity = loaded;
                document = loaded;
            }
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
        _documentIdentity = null;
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
