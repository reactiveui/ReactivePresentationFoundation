// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/PartEditor.cs.
using System.IO;
using System.IO.Packaging;
using System.Text;
using System.Xml;

namespace System.Windows.Xps.Packaging;

/// <summary>Opens the data of a package part as a stream, an XML writer or an XML reader, each at most once.</summary>
internal sealed class XpsPartEditor : IDisposable
{
    /// <summary>The part whose data is edited.</summary>
    private readonly PackagePart _part;

    /// <summary>Stores the data stream handed to callers.</summary>
    private Stream? _dataStream;

    /// <summary>Stores the XML writer over the part.</summary>
    private XmlTextWriter? _xmlWriter;

    /// <summary>Stores the XML reader over the part.</summary>
    private XmlReader? _xmlReader;

    /// <summary>Initializes a new instance of the <see cref="XpsPartEditor"/> class.</summary>
    /// <param name="part">The part whose data is edited.</param>
    internal XpsPartEditor(PackagePart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        _part = part;
    }

    /// <summary>Gets or sets a value indicating whether the editor writes the XML declaration and the root element itself.</summary>
    internal bool WritesRootElement { get; set; } = true;

    /// <summary>Gets a value indicating whether the root element has been started.</summary>
    internal bool IsRootElementWritten { get; private set; }

    /// <summary>Gets a value indicating whether an XML writer has been opened over the part.</summary>
    internal bool HasXmlWriter => _xmlWriter is not null;

    /// <summary>Gets the data stream of the part, opening it on first use.</summary>
    internal Stream DataStream => _dataStream ??= _part.GetStream(_part.Package.FileOpenAccess == FileAccess.Write ? FileMode.Create : FileMode.OpenOrCreate);

    /// <summary>Gets the XML writer over the part, creating the part data on first use.</summary>
    internal XmlWriter XmlWriter => _xmlWriter ??= new XmlTextWriter(_part.GetStream(FileMode.Create), Encoding.UTF8);

    /// <summary>Gets the XML reader over the part, opening the part data on first use.</summary>
    internal XmlReader XmlReader => _xmlReader ??= XmlReader.Create(
        _part.GetStream(FileMode.Open),
        new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = true });

    /// <inheritdoc/>
    public void Dispose() => Close();

    /// <summary>Starts the root element, with an XML declaration, when the editor is responsible for it.</summary>
    /// <param name="rootElement">The local name of the root element.</param>
    /// <param name="namespaceUri">The namespace of the root element.</param>
    internal void PrepareXmlWriter(string rootElement, string namespaceUri)
    {
        if (!WritesRootElement || IsRootElementWritten)
        {
            return;
        }

        var writer = XmlWriter;
        writer.WriteStartDocument();
        writer.WriteStartElement(rootElement, namespaceUri);
        IsRootElementWritten = true;
    }

    /// <summary>Writes buffered data to the part.</summary>
    internal void Flush()
    {
        _xmlWriter?.Flush();
        _dataStream?.Flush();
    }

    /// <summary>Closes the writer, the reader and the stream. An open root element is closed with the writer.</summary>
    internal void Close()
    {
        _xmlWriter?.Dispose();
        _xmlWriter = null;
        _xmlReader?.Dispose();
        _xmlReader = null;
        if (_dataStream is { CanWrite: true } stream)
        {
            stream.Dispose();
        }

        _dataStream = null;
    }
}
