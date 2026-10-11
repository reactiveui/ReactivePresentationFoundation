// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006Reader. Licensed under the MIT license.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Value, text and key record handling of <see cref="Baml2006Reader"/>.</summary>
public partial class Baml2006Reader
{
    /// <summary>Handles a Text record.</summary>
    private void ProcessText()
    {
        _ = ReadRecordSize();
        WriteText(_reader.ReadString());
    }

    /// <summary>Handles a TextWithId record.</summary>
    private void ProcessTextWithId()
    {
        _ = ReadRecordSize();
        WriteText(_tables.GetString(_reader.ReadInt16()));
    }

    /// <summary>Writes a text value, dropping insignificant whitespace.</summary>
    /// <param name="text">The text.</param>
    private void WriteText(string text)
    {
        if (!_insideKey && !_insideStaticResource)
        {
            InjectPropertyAndFrameIfNeeded(_tables.SchemaContext.GetXamlType(typeof(string)), 0);
        }

        if (string.IsNullOrWhiteSpace(text) && _frame.Member != XamlLanguage.PositionalParameters
            && IsWhitespaceDropped())
        {
            return;
        }

        _writer.WriteValue(text);
    }

    /// <summary>Determines whether whitespace-only text is insignificant for the open object or member.</summary>
    /// <returns>Whether the text is dropped.</returns>
    private bool IsWhitespaceDropped()
    {
        var type = _frame.XamlType;
        if (type?.IsCollection == true)
        {
            return !type.IsWhitespaceSignificantCollection;
        }

        var memberType = _frame.Member?.Type?.UnderlyingType;
        return memberType?.IsAssignableFrom(typeof(string)) == false;
    }

    /// <summary>Handles a TextWithConverter record.</summary>
    private void ProcessTextWithConverter()
    {
        _ = ReadRecordSize();
        var value = _reader.ReadString();
        _ = _reader.ReadInt16();
        if (_frame.Member is not null)
        {
            _writer.WriteValue(value);
            return;
        }

        CommonProcessProperty();
        _writer.WriteStartMember(XamlLanguage.Initialization);
        _writer.WriteValue(value);
        _writer.WriteEndMember();
    }

    /// <summary>Handles a LiteralContent record.</summary>
    private void ProcessLiteralContent()
    {
        _ = ReadRecordSize();
        var value = _reader.ReadString();
        _ = _reader.ReadInt32();
        _ = _reader.ReadInt32();
        if (_frame.Member is not null)
        {
            WriteXData(value);
            return;
        }

        var content = _frame.XamlType?.ContentProperty ?? throw new XamlParseException("BAML literal content has no content property.");
        CommonProcessProperty();
        _writer.WriteStartMember(content);
        WriteXData(value);
        _writer.WriteEndMember();
    }

    /// <summary>Writes an x:XData object.</summary>
    /// <param name="value">The markup text.</param>
    private void WriteXData(string value)
    {
        _writer.WriteStartObject(XamlLanguage.XData);
        _writer.WriteStartMember(XamlLanguage.XData.GetMember("Text"));
        _writer.WriteValue(value);
        _writer.WriteEndMember();
        _writer.WriteEndObject();
    }

    /// <summary>Handles a DefAttribute record.</summary>
    private void ProcessDefAttribute()
    {
        _ = ReadRecordSize();
        var value = _reader.ReadString();
        var name = _tables.GetString(_reader.ReadInt16());
        var property = _tables.SchemaContext.GetXamlDirective(XamlLanguage.Xaml2006Namespace, name);
        if (property == XamlLanguage.Key)
        {
            _frame.Key = new(value);
            return;
        }

        CommonProcessProperty();
        _writer.WriteStartMember(property);
        _writer.WriteValue(value);
        _writer.WriteEndMember();
    }

    /// <summary>Handles a DefAttributeKeyString record.</summary>
    private void ProcessDefAttributeKeyString()
    {
        _ = ReadRecordSize();
        var value = _tables.GetString(_reader.ReadInt16());
        _ = _reader.ReadInt32();
        _ = _reader.ReadBoolean();
        _ = _reader.ReadBoolean();
        AddKey(new(value));
    }

    /// <summary>Handles a DefAttributeKeyType record.</summary>
    private void ProcessDefAttributeKeyType()
    {
        var type = _tables.GetClrType(_reader.ReadInt16());
        _ = _reader.ReadByte();
        _ = _reader.ReadInt32();
        _ = _reader.ReadBoolean();
        _ = _reader.ReadBoolean();
        AddKey(new(type));
    }

    /// <summary>Records a key for deferred content or for the open object.</summary>
    /// <param name="key">The key.</param>
    private void AddKey(Baml2006KeyRecord key)
    {
        if (_frame.IsDeferredContent)
        {
            _keyList!.Add(key);
        }
        else
        {
            _frame.Key = key;
        }
    }

    /// <summary>Handles a StaticResourceStart record.</summary>
    private void ProcessStaticResourceStart()
    {
        var type = _tables.GetXamlType(_reader.ReadInt16());
        _ = _reader.ReadByte();
        var resource = new Baml2006StaticResource(type, _tables.SchemaContext);
        LastKeyResources().Add(resource);
        _insideStaticResource = true;
        _writers.Push(_writer);
        _writer = resource.ResourceNodeList.Writer;
        PushScope();
        _frame.XamlType = type;
    }

    /// <summary>Handles a StaticResourceEnd record.</summary>
    private void ProcessStaticResourceEnd()
    {
        var resources = LastKeyResources();
        var writer = ((Baml2006StaticResource)resources[^1]).ResourceNodeList.Writer;
        writer.WriteEndObject();
        writer.Close();
        _insideStaticResource = false;
        _writer = _writers.Pop();
        PopScope();
    }

    /// <summary>Handles a StaticResourceId record.</summary>
    private void ProcessStaticResourceId()
    {
        InjectPropertyAndFrameIfNeeded(_tables.SchemaContext.GetXamlType(typeof(StaticResourceExtension)), 0);
        var resource = CurrentKeyResources()[_reader.ReadInt16()];
        if (resource is Baml2006StaticResource recorded)
        {
            XamlServices.Transform(recorded.ResourceNodeList.GetReader(), _writer, false);
            return;
        }

        WriteStaticResourceExtension(resource);
    }

    /// <summary>Handles an OptimizedStaticResource record.</summary>
    private void ProcessOptimizedStaticResource()
    {
        var flags = _reader.ReadByte();
        LastKeyResources().Add(new Baml2006OptimizedStaticResource(flags, _reader.ReadInt16()));
    }

    /// <summary>Gets the resources of the most recently declared key.</summary>
    /// <returns>The resources.</returns>
    private List<object> LastKeyResources() => _keyList is null || _keyList.Count == 0
        ? throw new XamlParseException("A BAML static resource was found outside deferred content.")
        : _keyList[^1].StaticResources;
}
