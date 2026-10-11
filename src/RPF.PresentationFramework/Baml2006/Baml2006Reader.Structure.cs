// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006Reader. Licensed under the MIT license.
using System.Globalization;
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Element, frame and key handling of <see cref="Baml2006Reader"/>.</summary>
public partial class Baml2006Reader
{
    /// <summary>The mask that removes the assembly flags from a type assembly identifier.</summary>
    private const short AssemblyIdMask = 0x0FFF;

    /// <summary>The known property identifier of the visual tree of a template.</summary>
    private const short VisualTreeKnownPropertyId = -174;

    /// <summary>Opens a new frame.</summary>
    private void PushScope() => _frame = new(_frame.Depth + 1, _frame);

    /// <summary>Closes the current frame.</summary>
    private void PopScope() => _frame = _frame.Previous ?? throw new XamlParseException("BAML scope stack underflow.");

    /// <summary>Handles an ElementStart record.</summary>
    private void ProcessElementStart()
    {
        var type = _tables.GetXamlType(_reader.ReadInt16());
        var flags = _reader.ReadSByte();
        if (flags is < 0 or > MaxElementFlags)
        {
            throw new XamlParseException("Invalid BAML element flags.");
        }

        InjectPropertyAndFrameIfNeeded(type, flags);
        PushScope();
        _frame.XamlType = type;
        ReadElementPreamble();
        if ((flags & RetrievedFlag) != 0)
        {
            _writer.WriteGetObject();
        }
        else
        {
            _writer.WriteStartObject(type);
        }

        WriteBaseUri();
        WriteDeferredKey();
    }

    /// <summary>Reads the namespace and line records that follow an ElementStart record.</summary>
    private void ReadElementPreamble()
    {
        while (true)
        {
            var record = (RPF.Baml.BamlRecordType)_reader.ReadByte();
            if (record == RPF.Baml.BamlRecordType.XmlnsProperty)
            {
                ProcessXmlnsProperty();
            }
            else if (record == RPF.Baml.BamlRecordType.AssemblyInfo)
            {
                ProcessAssemblyInfo();
            }
            else if (record == RPF.Baml.BamlRecordType.LinePosition)
            {
                ProcessLinePosition();
            }
            else if (record == RPF.Baml.BamlRecordType.LineNumberAndPosition)
            {
                ProcessLineNumberAndPosition();
            }
            else
            {
                SkipBytes(-1);
                return;
            }
        }
    }

    /// <summary>Writes the base URI member on the root element.</summary>
    private void WriteBaseUri()
    {
        var baseUri = _settings.BaseUri?.ToString();
        if (_frame.Depth != 1 || string.IsNullOrEmpty(baseUri))
        {
            return;
        }

        _writer.WriteStartMember(XamlLanguage.Base);
        _writer.WriteValue(baseUri);
        _writer.WriteEndMember();
    }

    /// <summary>Writes the key of a deferred entry on its element.</summary>
    private void WriteDeferredKey()
    {
        if (_frame.Previous?.IsDeferredContent != true || _insideStaticResource)
        {
            return;
        }

        WriteKey(_keyList![_currentKey]);
        _currentKey++;
    }

    /// <summary>Writes an x:Key member.</summary>
    /// <param name="record">The key.</param>
    private void WriteKey(Baml2006KeyRecord record)
    {
        _writer.WriteStartMember(XamlLanguage.Key);
        if (record.KeyType is not null)
        {
            WriteTypeObject(_tables.SchemaContext.GetXamlType(record.KeyType));
        }
        else if (record.KeyNodeList is not null)
        {
            XamlServices.Transform(record.KeyNodeList.GetReader(), _writer, false);
        }
        else
        {
            _writer.WriteValue(record.KeyString);
        }

        _writer.WriteEndMember();
    }

    /// <summary>Handles an ElementEnd record.</summary>
    private void ProcessElementEnd()
    {
        RemoveImplicitFrame();
        if (_frame.Key is not null)
        {
            WriteKey(_frame.Key);
            _frame.Key = null;
        }

        if (_frame.DelayedConnectionId != -1)
        {
            WriteConnectionId(_frame.DelayedConnectionId);
        }

        _writer.WriteEndObject();
        if (_frame.IsDeferredContent)
        {
            _keyList = null;
        }

        PopScope();
    }

    /// <summary>Handles a KeyElementStart record.</summary>
    private void ProcessKeyElementStart()
    {
        var type = _tables.GetXamlType(_reader.ReadInt16());
        _ = _reader.ReadByte();
        _ = _reader.ReadInt32();
        _ = _reader.ReadBoolean();
        _ = _reader.ReadBoolean();
        PushScope();
        _frame.XamlType = type;
        var key = new Baml2006KeyRecord(_tables.SchemaContext);
        key.KeyNodeList!.Writer.WriteStartObject(type);
        _insideKey = true;
        _writers.Push(_writer);
        _writer = key.KeyNodeList.Writer;
        if (_frame.Previous!.IsDeferredContent)
        {
            _keyList!.Add(key);
        }
        else
        {
            _frame.Previous.Key = key;
        }
    }

    /// <summary>Handles a KeyElementEnd record.</summary>
    private void ProcessKeyElementEnd()
    {
        var key = _frame.Previous!.IsDeferredContent ? _keyList![^1] : _frame.Previous.Key!;
        key.KeyNodeList!.Writer.WriteEndObject();
        key.KeyNodeList.Writer.Close();
        _writer = _writers.Pop();
        _insideKey = false;
        PopScope();
    }

    /// <summary>Handles a ConnectionId record.</summary>
    private void ProcessConnectionId()
    {
        var connectionId = _reader.ReadInt32();
        if (_frame.Member is null)
        {
            CommonProcessProperty();
            WriteConnectionId(connectionId);
            return;
        }

        var frame = _frame.Flags == Baml2006ReaderFrameFlags.IsImplicit ? _frame.Previous! : _frame;
        frame.DelayedConnectionId = connectionId;
    }

    /// <summary>Writes an x:ConnectionId member.</summary>
    /// <param name="connectionId">The connection identifier.</param>
    private void WriteConnectionId(int connectionId)
    {
        _writer.WriteStartMember(XamlLanguage.ConnectionId);
        _writer.WriteValue(connectionId.ToString(CultureInfo.InvariantCulture));
        _writer.WriteEndMember();
    }

    /// <summary>Handles a ContentProperty record.</summary>
    private void ProcessContentProperty()
    {
        var propertyId = _reader.ReadInt16();
        if (propertyId == VisualTreeKnownPropertyId)
        {
            return;
        }

        _frame.ContentProperty = _tables.GetProperty(propertyId, null, false);
    }

    /// <summary>Handles a DeferableContentStart record.</summary>
    private void ProcessDeferableContentStart()
    {
        _ = _reader.ReadInt32();
        _keyList = [];
        _currentKey = 0;
        _frame.IsDeferredContent = true;
    }

    /// <summary>Handles an XmlnsProperty record.</summary>
    private void ProcessXmlnsProperty()
    {
        _ = ReadRecordSize();
        var prefix = _reader.ReadString();
        var xamlNamespace = QualifyClrNamespace(_reader.ReadString());
        _frame.AddNamespace(prefix, xamlNamespace);
        _writer.WriteNamespace(new(xamlNamespace, prefix));
        var count = _reader.ReadInt16();
        SkipBytes(count * sizeof(short));
    }

    /// <summary>Appends the local assembly to a CLR namespace that does not name one.</summary>
    /// <param name="uri">The namespace.</param>
    /// <returns>The qualified namespace.</returns>
    private string QualifyClrNamespace(string uri)
    {
        const string prefix = "clr-namespace:";
        if (!uri.StartsWith(prefix, StringComparison.Ordinal))
        {
            return uri;
        }

        var assemblyName = _settings.LocalAssembly?.GetName().Name;
        var semicolon = uri.IndexOf(';', StringComparison.Ordinal);
        if (semicolon < 0)
        {
            return assemblyName is null ? uri : $"{uri};assembly={assemblyName}";
        }

        var equals = uri.IndexOf('=', StringComparison.Ordinal);
        if (equals < 0)
        {
            throw new ArgumentException($"Missing '=' in URI {uri}.", nameof(uri));
        }

        if (!uri.AsSpan(semicolon + 1, equals - semicolon - 1).Equals("assembly", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Part between ';' and '=' is not 'assembly' in URI {uri}.", nameof(uri));
        }

        return uri.AsSpan(equals + 1).TrimStart().IsEmpty && assemblyName is not null ? uri + assemblyName : uri;
    }

    /// <summary>Handles a LinePosition record.</summary>
    private void ProcessLinePosition() => _linePosition = _reader.ReadInt32();

    /// <summary>Handles a LineNumberAndPosition record.</summary>
    private void ProcessLineNumberAndPosition()
    {
        _lineNumber = _reader.ReadInt32();
        _linePosition = _reader.ReadInt32();
    }

    /// <summary>Handles a PIMapping record.</summary>
    private void ProcessPIMapping()
    {
        _ = ReadRecordSize();
        _ = _reader.ReadString();
        _ = _reader.ReadString();
        _ = _reader.ReadInt16();
    }

    /// <summary>Handles an AssemblyInfo record.</summary>
    private void ProcessAssemblyInfo()
    {
        _ = ReadRecordSize();
        var id = _reader.ReadInt16();
        _tables.AddAssembly(id, _reader.ReadString());
    }

    /// <summary>Handles a TypeInfo record.</summary>
    private void ProcessTypeInfo()
    {
        _ = ReadRecordSize();
        var typeId = _reader.ReadInt16();
        var assemblyId = (short)(_reader.ReadInt16() & AssemblyIdMask);
        _tables.AddType(typeId, assemblyId, _reader.ReadString());
    }

    /// <summary>Handles a TypeSerializerInfo record.</summary>
    private void ProcessTypeSerializerInfo()
    {
        _ = ReadRecordSize();
        var typeId = _reader.ReadInt16();
        var assemblyId = (short)(_reader.ReadInt16() & AssemblyIdMask);
        _tables.AddType(typeId, assemblyId, _reader.ReadString());
        _ = _reader.ReadInt16();
    }

    /// <summary>Handles an AttributeInfo record.</summary>
    private void ProcessAttributeInfo()
    {
        _ = ReadRecordSize();
        var propertyId = _reader.ReadInt16();
        var ownerId = _reader.ReadInt16();
        _ = _reader.ReadByte();
        _tables.AddProperty(propertyId, ownerId, _reader.ReadString());
    }

    /// <summary>Handles a StringInfo record.</summary>
    private void ProcessStringInfo()
    {
        _ = ReadRecordSize();
        var id = _reader.ReadInt16();
        _tables.AddString(id, _reader.ReadString());
    }
}
