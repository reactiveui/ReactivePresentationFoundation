// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Converts writer calls into buffered records.</summary>
internal sealed class XamlBufferWriter : XamlWriter, IXamlLineInfoConsumer
{
    /// <summary>The receiving buffer.</summary>
    private readonly Action<XamlBufferNode> _add;

    /// <summary>Initializes a new instance of the <see cref="XamlBufferWriter"/> class.</summary>
    /// <param name="schemaContext">The shared schema context.</param>
    /// <param name="add">The callback accepting each record.</param>
    internal XamlBufferWriter(XamlSchemaContext schemaContext, Action<XamlBufferNode> add)
    {
        SchemaContext = schemaContext;
        _add = add;
    }

    /// <inheritdoc/>
    public override XamlSchemaContext SchemaContext { get; }

    /// <inheritdoc/>
    public bool ShouldProvideLineInfo
    {
        get
        {
            ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlWriter));
            return true;
        }
    }

    /// <inheritdoc/>
    public override void WriteGetObject() => Add(new(XamlNodeType.GetObject));

    /// <inheritdoc/>
    public override void WriteStartObject(XamlType type) => Add(new(XamlNodeType.StartObject, type));

    /// <inheritdoc/>
    public override void WriteEndObject() => Add(new(XamlNodeType.EndObject));

    /// <inheritdoc/>
    public override void WriteStartMember(XamlMember xamlMember) => Add(new(XamlNodeType.StartMember, xamlMember));

    /// <inheritdoc/>
    public override void WriteEndMember() => Add(new(XamlNodeType.EndMember));

    /// <inheritdoc/>
    public override void WriteValue(object value) => Add(new(XamlNodeType.Value, value));

    /// <inheritdoc/>
    public override void WriteNamespace(NamespaceDeclaration namespaceDeclaration) => Add(new(XamlNodeType.NamespaceDeclaration, namespaceDeclaration));

    /// <inheritdoc/>
    public void SetLineInfo(int lineNumber, int linePosition) => Add(new(isLineInfo: true, lineNumber: lineNumber, linePosition: linePosition));

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (!IsDisposed)
        {
            _add(new(isEof: true));
        }

        base.Dispose(disposing);
    }

    /// <summary>Checks the writer state and appends a record.</summary>
    /// <param name="node">The record to append.</param>
    private void Add(in XamlBufferNode node)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlWriter));
        _add(node);
    }
}
