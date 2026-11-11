// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006Reader. Licensed under the MIT license.
using System.Text;
using System.Xaml;
using RPF.Baml;

namespace System.Windows.Baml2006;

/// <summary>Reads a compiled BAML stream as a XAML node stream.</summary>
/// <remarks>
/// The reader always produces the text form of the node stream: values are strings, and type, static and
/// custom-serialized values are expressed as markup extension objects or text.
/// </remarks>
public partial class Baml2006Reader : XamlReader, IXamlLineInfo
{
    /// <summary>The highest valid element flags value.</summary>
    private const int MaxElementFlags = 3;

    /// <summary>The element flag that marks a retrieved object.</summary>
    private const int RetrievedFlag = 2;

    /// <summary>The number of bytes in a document start record.</summary>
    private const int DocumentStartSize = 6;

    /// <summary>The number of version integers in the header.</summary>
    private const int HeaderVersionCount = 3;

    /// <summary>The handlers of the record types.</summary>
    private readonly Dictionary<BamlRecordType, Action> _handlers;

    /// <summary>The reader of the binary stream.</summary>
    private readonly BinaryReader _reader;

    /// <summary>The reader settings.</summary>
    private readonly XamlReaderSettings _settings;

    /// <summary>The identifier tables.</summary>
    private readonly Baml2006Tables _tables;

    /// <summary>The queue that holds produced nodes.</summary>
    private readonly XamlNodeQueue _queue;

    /// <summary>The reader of the produced nodes.</summary>
    private readonly XamlReader _nodes;

    /// <summary>The stack of writers that are replaced while keys are collected.</summary>
    private readonly Stack<XamlWriter> _writers = new();

    /// <summary>The current writer.</summary>
    private XamlWriter _writer;

    /// <summary>The current frame.</summary>
    private Baml2006ReaderFrame _frame = new(0, null);

    /// <summary>The keys of the deferred content in progress.</summary>
    private List<Baml2006KeyRecord>? _keyList;

    /// <summary>The index of the next key.</summary>
    private int _currentKey;

    /// <summary>Whether a key element is being read.</summary>
    private bool _insideKey;

    /// <summary>Whether a static resource is being read.</summary>
    private bool _insideStaticResource;

    /// <summary>The frame depth at which a dictionary item is being buffered, or -1.</summary>
    private int _bufferedItemDepth = -1;

    /// <summary>The buffered first item of a dictionary.</summary>
    private XamlNodeList? _bufferedItem;

    /// <summary>The current line number.</summary>
    private int _lineNumber;

    /// <summary>The current line position.</summary>
    private int _linePosition;

    /// <summary>Whether the end of the stream was reached.</summary>
    private bool _isEof;

    /// <summary>Initializes a new instance of the <see cref="Baml2006Reader"/> class over a file.</summary>
    /// <param name="fileName">The path of the BAML file.</param>
    public Baml2006Reader(string fileName)
        : this(File.OpenRead(fileName), new XamlReaderSettings(), true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Baml2006Reader"/> class over a stream.</summary>
    /// <param name="stream">The BAML stream.</param>
    public Baml2006Reader(Stream stream)
        : this(stream, new XamlReaderSettings(), false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Baml2006Reader"/> class over a stream.</summary>
    /// <param name="stream">The BAML stream.</param>
    /// <param name="xamlReaderSettings">The reader settings.</param>
    public Baml2006Reader(Stream stream, XamlReaderSettings xamlReaderSettings)
        : this(stream, xamlReaderSettings, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Baml2006Reader"/> class.</summary>
    /// <param name="stream">The BAML stream.</param>
    /// <param name="settings">The reader settings.</param>
    /// <param name="ownsStream">Whether disposing the reader closes the stream.</param>
    private Baml2006Reader(Stream stream, XamlReaderSettings settings, bool ownsStream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _reader = new(stream, Encoding.UTF8, !ownsStream);
        XamlSchemaContext context = WpfSharedXamlSchemaContext.Instance;
        _tables = new(context, settings.LocalAssembly);
        _queue = new(context);
        _nodes = _queue.Reader;
        _writer = _queue.Writer;
        _handlers = CreateHandlers();
        ReadHeader();
    }

    /// <inheritdoc/>
    public override bool IsEof => _isEof;

    /// <inheritdoc/>
    public override XamlNodeType NodeType => _nodes.NodeType;

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace => _nodes.Namespace;

    /// <inheritdoc/>
    public override XamlSchemaContext SchemaContext => _nodes.SchemaContext;

    /// <inheritdoc/>
    public override XamlType Type => _nodes.Type;

    /// <inheritdoc/>
    public override object Value => _nodes.Value;

    /// <inheritdoc/>
    public override XamlMember Member => _nodes.Member;

    /// <inheritdoc/>
    bool IXamlLineInfo.HasLineInfo => true;

    /// <inheritdoc/>
    int IXamlLineInfo.LineNumber => _lineNumber;

    /// <inheritdoc/>
    int IXamlLineInfo.LinePosition => _linePosition;

    /// <inheritdoc/>
    public override bool Read()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (_isEof)
        {
            return false;
        }

        while (!_nodes.Read())
        {
            if (!ProcessRecords())
            {
                _isEof = true;
                return false;
            }
        }

        if (_reader.BaseStream.Length != _reader.BaseStream.Position || _nodes.NodeType == XamlNodeType.EndObject)
        {
            return true;
        }

        _isEof = true;
        return false;
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _writer.Close();
            _reader.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>Reads the signature and version header.</summary>
    private void ReadHeader()
    {
        var signatureLength = _reader.ReadInt32();
        var skip = signatureLength + (HeaderVersionCount * sizeof(int));
        var stream = _reader.BaseStream;
        if (!stream.CanSeek)
        {
            _ = _reader.ReadBytes(skip);
            return;
        }

        stream.Position += skip;
    }

    /// <summary>Processes records until at least one node is produced.</summary>
    /// <returns>Whether a node was produced.</returns>
    private bool ProcessRecords()
    {
        var initial = _queue.Count;
        while (ProcessRecord())
        {
            if (_queue.Count > initial)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads and processes one record.</summary>
    /// <returns>Whether processing can continue.</returns>
    private bool ProcessRecord()
    {
        if (_reader.BaseStream.Position == _reader.BaseStream.Length)
        {
            _isEof = true;
            return false;
        }

        var record = (BamlRecordType)_reader.ReadByte();
        if (record == BamlRecordType.DocumentEnd)
        {
            return false;
        }

        if (!_handlers.TryGetValue(record, out var handler))
        {
            throw new XamlParseException($"Unknown BAML record type {record}.");
        }

        handler();
        return true;
    }

    /// <summary>Creates the table of record handlers.</summary>
    /// <returns>The handlers.</returns>
    private Dictionary<BamlRecordType, Action> CreateHandlers()
    {
        Dictionary<BamlRecordType, Action> handlers = new()
        {
            [BamlRecordType.DocumentStart] = () => SkipBytes(DocumentStartSize),
            [BamlRecordType.ElementStart] = ProcessElementStart,
            [BamlRecordType.ElementEnd] = ProcessElementEnd,
            [BamlRecordType.KeyElementStart] = ProcessKeyElementStart,
            [BamlRecordType.KeyElementEnd] = ProcessKeyElementEnd,
            [BamlRecordType.XmlnsProperty] = static () => throw new XamlParseException("Found unexpected Xmlns BAML record."),
            [BamlRecordType.ConnectionId] = ProcessConnectionId,
            [BamlRecordType.ContentProperty] = ProcessContentProperty,
            [BamlRecordType.DeferableContentStart] = ProcessDeferableContentStart,
            [BamlRecordType.LinePosition] = ProcessLinePosition,
            [BamlRecordType.LineNumberAndPosition] = ProcessLineNumberAndPosition,
        };
        AddPropertyHandlers(handlers);
        AddValueHandlers(handlers);
        AddTableHandlers(handlers);
        return handlers;
    }

    /// <summary>Adds the handlers of property records.</summary>
    /// <param name="handlers">The handler table.</param>
    private void AddPropertyHandlers(Dictionary<BamlRecordType, Action> handlers)
    {
        handlers[BamlRecordType.Property] = ProcessProperty;
        handlers[BamlRecordType.PropertyCustom] = ProcessPropertyCustom;
        handlers[BamlRecordType.PropertyWithConverter] = ProcessPropertyWithConverter;
        handlers[BamlRecordType.PropertyWithExtension] = ProcessPropertyWithExtension;
        handlers[BamlRecordType.PropertyTypeReference] = ProcessPropertyTypeReference;
        handlers[BamlRecordType.PropertyWithStaticResourceId] = ProcessPropertyWithStaticResourceId;
        handlers[BamlRecordType.ConstructorParametersStart] = ProcessConstructorParametersStart;
        handlers[BamlRecordType.ConstructorParameterType] = ProcessConstructorParameterType;
        handlers[BamlRecordType.ConstructorParametersEnd] = ProcessConstructorParametersEnd;
        handlers[BamlRecordType.PropertyComplexStart] = ProcessPropertyStart;
        handlers[BamlRecordType.PropertyArrayStart] = ProcessPropertyStart;
        handlers[BamlRecordType.PropertyIListStart] = ProcessPropertyStart;
        handlers[BamlRecordType.PropertyIDictionaryStart] = ProcessPropertyStart;
        handlers[BamlRecordType.PropertyComplexEnd] = ProcessPropertyEnd;
        handlers[BamlRecordType.PropertyArrayEnd] = ProcessPropertyEnd;
        handlers[BamlRecordType.PropertyIListEnd] = ProcessPropertyEnd;
        handlers[BamlRecordType.PropertyIDictionaryEnd] = ProcessPropertyIDictionaryEnd;
    }

    /// <summary>Adds the handlers of value records.</summary>
    /// <param name="handlers">The handler table.</param>
    private void AddValueHandlers(Dictionary<BamlRecordType, Action> handlers)
    {
        handlers[BamlRecordType.StaticResourceId] = ProcessStaticResourceId;
        handlers[BamlRecordType.StaticResourceStart] = ProcessStaticResourceStart;
        handlers[BamlRecordType.StaticResourceEnd] = ProcessStaticResourceEnd;
        handlers[BamlRecordType.OptimizedStaticResource] = ProcessOptimizedStaticResource;
        handlers[BamlRecordType.Text] = ProcessText;
        handlers[BamlRecordType.TextWithConverter] = ProcessTextWithConverter;
        handlers[BamlRecordType.TextWithId] = ProcessTextWithId;
        handlers[BamlRecordType.LiteralContent] = ProcessLiteralContent;
        handlers[BamlRecordType.DefAttribute] = ProcessDefAttribute;
        handlers[BamlRecordType.DefAttributeKeyString] = ProcessDefAttributeKeyString;
        handlers[BamlRecordType.DefAttributeKeyType] = ProcessDefAttributeKeyType;
        handlers[BamlRecordType.PresentationOptionsAttribute] = ProcessPresentationOptionsAttribute;
    }

    /// <summary>Adds the handlers of table records and the records that are not supported.</summary>
    /// <param name="handlers">The handler table.</param>
    private void AddTableHandlers(Dictionary<BamlRecordType, Action> handlers)
    {
        handlers[BamlRecordType.PIMapping] = ProcessPIMapping;
        handlers[BamlRecordType.AssemblyInfo] = ProcessAssemblyInfo;
        handlers[BamlRecordType.TypeInfo] = ProcessTypeInfo;
        handlers[BamlRecordType.TypeSerializerInfo] = ProcessTypeSerializerInfo;
        handlers[BamlRecordType.AttributeInfo] = ProcessAttributeInfo;
        handlers[BamlRecordType.StringInfo] = ProcessStringInfo;
        BamlRecordType[] unsupported =
        [
            BamlRecordType.NamedElementStart,
            BamlRecordType.PropertyStringReference,
            BamlRecordType.ProcessingInstruction,
            BamlRecordType.DefTag,
            BamlRecordType.EndAttributes,
            BamlRecordType.XmlAttribute,
            BamlRecordType.Comment,
            BamlRecordType.ClrEvent,
            BamlRecordType.RoutedEvent,
        ];
        foreach (var record in unsupported)
        {
            handlers[record] = () => throw new NotSupportedException($"BAML record {record} is not supported.");
        }
    }

    /// <summary>Skips bytes of the stream.</summary>
    /// <param name="count">The signed number of bytes.</param>
    private void SkipBytes(long count) => _reader.BaseStream.Seek(count, SeekOrigin.Current);

    /// <summary>Reads the size of a variable-length record.</summary>
    /// <returns>The size of the record including the size field itself.</returns>
    private int ReadRecordSize()
    {
        var offset = _reader.BaseStream.Position;
        var value = _reader.Read7BitEncodedInt();
        var encoded = (int)(_reader.BaseStream.Position - offset);
        return encoded == 1 ? value : value - encoded + 1;
    }
}
