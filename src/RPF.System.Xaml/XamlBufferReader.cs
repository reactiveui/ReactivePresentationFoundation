// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Exposes buffered node payloads and source coordinates.</summary>
/// <param name="schemaContext">The shared schema context.</param>
/// <param name="hasLineInfo">Whether the buffer contains line records.</param>
internal abstract class XamlBufferReader(XamlSchemaContext schemaContext, bool hasLineInfo) : XamlReader, IXamlLineInfo
{
    /// <inheritdoc/>
    public override XamlNodeType NodeType => CurrentNode.NodeType;

    /// <inheritdoc/>
    public override bool IsEof => CurrentNode.IsEof;

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace => NodeType == XamlNodeType.NamespaceDeclaration ? (NamespaceDeclaration)CurrentNode.Data : null;

    /// <inheritdoc/>
    public override XamlType Type => NodeType == XamlNodeType.StartObject ? (XamlType)CurrentNode.Data : null;

    /// <inheritdoc/>
    public override object Value => NodeType == XamlNodeType.Value ? CurrentNode.Data : null;

    /// <inheritdoc/>
    public override XamlMember Member => NodeType == XamlNodeType.StartMember ? (XamlMember)CurrentNode.Data : null;

    /// <inheritdoc/>
    public override XamlSchemaContext SchemaContext { get; } = schemaContext;

    /// <inheritdoc/>
    public bool HasLineInfo { get; internal set; } = hasLineInfo;

    /// <inheritdoc/>
    public int LineNumber => CurrentLine.LineNumber;

    /// <inheritdoc/>
    public int LinePosition => CurrentLine.LinePosition;

    /// <summary>Gets or sets the current node.</summary>
    protected XamlBufferNode CurrentNode { get; set; }

    /// <summary>Gets or sets the last consumed line record.</summary>
    protected XamlBufferNode CurrentLine { get; set; }
}
