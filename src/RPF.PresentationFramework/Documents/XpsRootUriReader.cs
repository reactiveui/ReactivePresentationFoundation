// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, FixedSchema.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.IO.Packaging;
using System.Windows.Markup;
using System.Xml;

namespace System.Windows.Documents;

/// <summary>Checks the first element namespace and lazily validates accessed XPS resource URI values.</summary>
/// <remarks>
/// This unwired reader preserves WPF's accessor asymmetry and reference-identity value cache.
/// A successful Read alone does not establish URI validity: checks occur when values are accessed.
/// The caller must supply the appropriate schema, compatibility, package, and resource scopes.
/// This reader does not construct objects or expose a document-loading entry point.
/// </remarks>
internal sealed class XpsRootUriReader : XmlWrappingReader
{
    /// <summary>The trusted part's schema policy.</summary>
    private readonly XpsPartPolicy _policy;

    /// <summary>The absolute originating package location.</summary>
    private readonly Uri _packageUri;

    /// <summary>The source part location used to resolve relative resource references.</summary>
    private readonly Uri _partUri;

    /// <summary>The node-aware resource reference validator.</summary>
    private readonly XpsUriReferenceValidator _references;

    /// <summary>The last accessed value object, compared by reference rather than content.</summary>
    private string? _lastAttribute;

    /// <summary>The number of calls to Read, including unsuccessful reads.</summary>
    private int _node;

    /// <summary>Whether the first element's namespace has already been accepted.</summary>
    private bool _rootNamespaceChecked;

    /// <summary>Initializes a new instance of the <see cref="XpsRootUriReader"/> class.</summary>
    /// <param name="reader">The owned underlying XML reader.</param>
    /// <param name="policy">The trusted part policy.</param>
    /// <param name="packageUri">The absolute originating package location.</param>
    /// <param name="partUri">The source part location.</param>
    /// <param name="references">The applicable resource reference validator.</param>
    private XpsRootUriReader(XmlReader reader, XpsPartPolicy policy, Uri packageUri, Uri partUri, XpsUriReferenceValidator references)
        : base(reader)
    {
        _policy = policy;
        _packageUri = packageUri;
        _partUri = partUri;
        _references = references;
    }

    /// <inheritdoc/>
    public override string Value
    {
        get
        {
            CheckUri(Reader.Value);
            return Reader.Value;
        }
    }

    /// <inheritdoc/>
    public override string? GetAttribute(string name)
    {
        string? attribute = Reader.GetAttribute(name);
        CheckUri(name, attribute);
        return attribute;
    }

    /// <inheritdoc/>
    public override string? GetAttribute(string name, string? namespaceURI)
    {
        string? attribute = Reader.GetAttribute(name, namespaceURI);
        CheckUri(attribute);
        return attribute;
    }

    /// <inheritdoc/>
    public override string GetAttribute(int i)
    {
        string attribute = Reader.GetAttribute(i);
        CheckUri(attribute);
        return attribute;
    }

    /// <inheritdoc/>
    public override bool Read()
    {
        _node++;
        bool result = Reader.Read();
        if (Reader.NodeType == XmlNodeType.Element && !_rootNamespaceChecked)
        {
            if (!_policy.IsValidRootNamespace(Reader.NamespaceURI))
            {
                throw new FileFormatException(XpsValidationMessages.UnsupportedRootNamespace);
            }

            _rootNamespaceChecked = true;
        }

        return result;
    }

    /// <summary>Creates a root and URI-checking reader around an already configured XML pipeline.</summary>
    /// <param name="reader">The owned underlying XML reader.</param>
    /// <param name="policy">The trusted part schema policy.</param>
    /// <param name="packageUri">The originating package location.</param>
    /// <param name="partUri">The source part location.</param>
    /// <param name="references">The node-aware resource policy.</param>
    /// <returns>The accessor-validating reader.</returns>
    internal static XmlReader Create(XmlReader reader, XpsPartPolicy policy, Uri packageUri, Uri partUri, XpsUriReferenceValidator references) =>
        new XpsRootUriReader(reader, policy, packageUri, partUri, references);

    /// <summary>Checks a value using the underlying reader's current local name.</summary>
    /// <param name="attribute">The accessed value object.</param>
    private void CheckUri(string? attribute) => CheckUri(Reader.LocalName, attribute);

    /// <summary>Checks resource URI tokens only when a different value object is accessed.</summary>
    /// <param name="name">The local name supplied by the accessor.</param>
    /// <param name="attribute">The accessed attribute value.</param>
    private void CheckUri(string name, string? attribute)
    {
        if (ReferenceEquals(attribute, _lastAttribute))
        {
            return;
        }

        _lastAttribute = attribute;

        // WPF passes missing attribute values through to extraction after the identity check.
        string[]? tokens = _policy.ExtractUriFromAttribute(name, attribute!);
        if (tokens is null)
        {
            return;
        }

        foreach (string token in tokens)
        {
            if (token.Length > 0)
            {
                Uri target = PackUriHelper.ResolvePartUri(_partUri, new(token, UriKind.Relative));
                Uri absoluteTarget = PackUriHelper.Create(_packageUri, target);
                _references.Validate(_node, absoluteTarget);
            }
        }
    }
}
