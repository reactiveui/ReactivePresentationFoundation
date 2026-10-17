// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Xml;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Writes XAML nodes as XML using a schema context.</summary>
public partial class XamlXmlWriter : XamlWriter
{
    /// <summary>The caller's schema context.</summary>
    private readonly XamlSchemaContext _schemaContext;

    /// <summary>The independent construction settings.</summary>
    private readonly XamlXmlWriterSettings _settings;

    /// <summary>The XML output receiving committed nodes.</summary>
    private readonly XmlWriter _output;

    /// <summary>The open XAML objects, including collection retrieval frames.</summary>
    private readonly Stack<XmlObjectFrame> _objects = new();

    /// <summary>Declarations awaiting the next object.</summary>
    private readonly SortedDictionary<string, string> _namespaces = new(StringComparer.Ordinal);

    /// <summary>Whether a root object has started successfully.</summary>
    private bool _rootStarted;

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriter"/> class.</summary>
    /// <param name="stream">The XML output stream.</param>
    /// <param name="schemaContext">The schema context.</param>
    public XamlXmlWriter(Stream stream, XamlSchemaContext schemaContext)
        : this(stream, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriter"/> class.</summary>
    /// <param name="stream">The XML output stream.</param>
    /// <param name="schemaContext">The schema context.</param>
    /// <param name="settings">The writer settings.</param>
    public XamlXmlWriter(Stream stream, XamlSchemaContext schemaContext, XamlXmlWriterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _schemaContext = schemaContext;
        _settings = settings?.Copy() ?? new();
        _output = XmlWriter.Create(stream, new XmlWriterSettings { CloseOutput = _settings.CloseOutput });
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriter"/> class.</summary>
    /// <param name="textWriter">The XML text output.</param>
    /// <param name="schemaContext">The schema context.</param>
    public XamlXmlWriter(TextWriter textWriter, XamlSchemaContext schemaContext)
        : this(textWriter, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriter"/> class.</summary>
    /// <param name="textWriter">The XML text output.</param>
    /// <param name="schemaContext">The schema context.</param>
    /// <param name="settings">The writer settings.</param>
    public XamlXmlWriter(TextWriter textWriter, XamlSchemaContext schemaContext, XamlXmlWriterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(textWriter);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _schemaContext = schemaContext;
        _settings = settings?.Copy() ?? new();
        _output = XmlWriter.Create(textWriter, new XmlWriterSettings { CloseOutput = _settings.CloseOutput });
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriter"/> class.</summary>
    /// <param name="xmlWriter">The XML output writer.</param>
    /// <param name="schemaContext">The schema context.</param>
    public XamlXmlWriter(XmlWriter xmlWriter, XamlSchemaContext schemaContext)
        : this(xmlWriter, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriter"/> class.</summary>
    /// <param name="xmlWriter">The XML output writer.</param>
    /// <param name="schemaContext">The schema context.</param>
    /// <param name="settings">The writer settings.</param>
    public XamlXmlWriter(XmlWriter xmlWriter, XamlSchemaContext schemaContext, XamlXmlWriterSettings settings)
    {
        ArgumentNullException.ThrowIfNull(xmlWriter);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _schemaContext = schemaContext;
        _settings = settings?.Copy() ?? new();
        _output = xmlWriter;
    }

    /// <summary>Gets an independent snapshot of this writer's settings.</summary>
    public XamlXmlWriterSettings Settings
    {
        get => _settings.Copy();
    }

    /// <summary>Gets the schema context used by this writer.</summary>
    public override XamlSchemaContext SchemaContext
    {
        get => _schemaContext;
    }

    /// <summary>Flushes committed XML to the output.</summary>
    public void Flush() => _output.Flush();

    /// <summary>Closes XML output and marks the XAML writer disposed.</summary>
    /// <param name="disposing">Whether managed disposal was requested.</param>
    protected override void Dispose(bool disposing)
    {
        try
        {
            if (!IsDisposed && disposing)
            {
                if (_settings.CloseOutput)
                {
                    _output.Close();
                }
                else
                {
                    _output.Flush();
                }
            }
        }
        finally
        {
            base.Dispose(disposing);
            if (_output.WriteState != WriteState.Closed)
            {
                _output.Close();
            }
        }
    }

    /// <summary>Creates the canonical invalid-transition error.</summary>
    /// <param name="operation">The public node operation.</param>
    /// <returns>The writer exception.</returns>
    private static XamlXmlWriterException InvalidState(string operation) =>
        new($"Unable to call '{operation}' in current state.");

    /// <summary>Checks disposal before validating a node's arguments.</summary>
    private void CheckDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlXmlWriter));
}
