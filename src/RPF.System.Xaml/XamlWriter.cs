// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides the base contract for writing a stream of XAML nodes.</summary>
public abstract class XamlWriter : IDisposable
{
    /// <summary>Whether disposal has been requested.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="XamlWriter"/> class.</summary>
    protected XamlWriter()
    {
    }

    /// <summary>Gets the schema context used by the writer.</summary>
    public abstract XamlSchemaContext SchemaContext { get; }

    /// <summary>Gets a value indicating whether the writer has been disposed.</summary>
    protected bool IsDisposed => _isDisposed;

    /// <summary>Writes a node that retrieves the current member's existing object.</summary>
    public abstract void WriteGetObject();

    /// <summary>Writes the beginning of an object.</summary>
    /// <param name="type">The object's XAML type.</param>
    public abstract void WriteStartObject(XamlType type);

    /// <summary>Writes the end of an object.</summary>
    public abstract void WriteEndObject();

    /// <summary>Writes the beginning of a member.</summary>
    /// <param name="xamlMember">The member to write.</param>
    public abstract void WriteStartMember(XamlMember xamlMember);

    /// <summary>Writes the end of a member.</summary>
    public abstract void WriteEndMember();

    /// <summary>Writes a value node.</summary>
    /// <param name="value">The value to write.</param>
    public abstract void WriteValue(object value);

    /// <summary>Writes a namespace declaration.</summary>
    /// <param name="namespaceDeclaration">The namespace declaration to write.</param>
    public abstract void WriteNamespace(NamespaceDeclaration namespaceDeclaration);

    /// <summary>Copies the current node of a reader without advancing the reader.</summary>
    /// <param name="reader">The reader whose current node is copied.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "RCS1079:Throwing of new NotImplementedException",
        Justification = "Canonical XamlWriter rejects unknown node kinds with this exception.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2485:Do not throw NotImplementedException",
        Justification = "Canonical XamlWriter rejects unknown node kinds with this exception.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1534:Remove unnecessary switch section braces",
        Justification = "SST1525 and RCS1111 require braces for these call-and-break sections; retaining them resolves the contradictory style rules without changing dispatch.")]
    public void WriteNode(XamlReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        switch (reader.NodeType)
        {
            case XamlNodeType.NamespaceDeclaration:
            {
                WriteNamespace(reader.Namespace);
                break;
            }

            case XamlNodeType.StartObject:
            {
                WriteStartObject(reader.Type);
                break;
            }

            case XamlNodeType.GetObject:
            {
                WriteGetObject();
                break;
            }

            case XamlNodeType.EndObject:
            {
                WriteEndObject();
                break;
            }

            case XamlNodeType.StartMember:
            {
                WriteStartMember(reader.Member);
                break;
            }

            case XamlNodeType.EndMember:
            {
                WriteEndMember();
                break;
            }

            case XamlNodeType.Value:
            {
                WriteValue(reader.Value);
                break;
            }

            case XamlNodeType.None:
                break;
            default:
                throw new NotImplementedException("Missing case in Default processing of XamlNodes.");
        }
    }

    /// <summary>Closes the writer and releases its resources.</summary>
    public void Close() => ((IDisposable)this).Dispose();

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases resources used by the writer.</summary>
    /// <param name="disposing">True when managed resources can be released.</param>
    protected virtual void Dispose(bool disposing) => _isDisposed = true;
}
