// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlTreeNode.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>The node of literal content.</summary>
internal sealed class BamlLiteralContentNode : BamlTreeNode
{
    /// <summary>The content that the record holds, which tells whether the content was changed.</summary>
    private string _originalContent;

    /// <summary>Initializes a new instance of the <see cref="BamlLiteralContentNode"/> class.</summary>
    /// <param name="literalContent">The content.</param>
    /// <param name="record">The record that holds the content, or null for content that is created.</param>
    internal BamlLiteralContentNode(string literalContent, BamlRecord record = null)
        : base(BamlNodeType.LiteralContent)
    {
        Content = literalContent;
        Record = record;
        _originalContent = record is null ? null : literalContent;
    }

    /// <summary>Gets or sets the content.</summary>
    internal string Content { get; set; }

    /// <summary>Gets the record that holds the content.</summary>
    internal BamlRecord Record { get; }

    /// <inheritdoc/>
    internal override BamlTreeNode Copy() => new BamlLiteralContentNode(Content, Record) { _originalContent = _originalContent };

    /// <inheritdoc/>
    internal override void Serialize(BamlTreeWriter writer) => writer.WriteLiteralContent(Record, Content, Content != _originalContent);
}

#nullable restore annotations
