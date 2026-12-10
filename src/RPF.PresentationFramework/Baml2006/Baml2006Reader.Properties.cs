// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006Reader. Licensed under the MIT license.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Property record handling of <see cref="Baml2006Reader"/>.</summary>
public partial class Baml2006Reader
{
    /// <summary>The mask of the extension type identifier in a PropertyWithExtension record.</summary>
    private const short ExtensionIdMask = 0x0FFF;

    /// <summary>The flag that marks a type reference value.</summary>
    private const short TypeValueMask = 0x4000;

    /// <summary>The flag that marks a static member value.</summary>
    private const short StaticValueMask = 0x2000;

    /// <summary>The identifier of the boolean converter serializer.</summary>
    private const short BooleanSerializerId = 46;

    /// <summary>The identifier of the enumeration converter serializer.</summary>
    private const short EnumSerializerId = 195;

    /// <summary>The identifier of the dependency property serializer.</summary>
    private const short DependencyPropertySerializerId = 137;

    /// <summary>The identifier of the brush serializer.</summary>
    private const short BrushSerializerId = 744;

    /// <summary>The identifier of the integer collection serializer.</summary>
    private const short Int32CollectionSerializerId = 745;

    /// <summary>The identifier of the path data serializer.</summary>
    private const short PathDataSerializerId = 746;

    /// <summary>The identifier of the serializer of the collection of three-dimensional points.</summary>
    private const short Point3DCollectionSerializerId = 747;

    /// <summary>The identifier of the point collection serializer.</summary>
    private const short PointCollectionSerializerId = 748;

    /// <summary>The identifier of the serializer of the collection of three-dimensional vectors.</summary>
    private const short Vector3DCollectionSerializerId = 752;

    /// <summary>The number of fixed bytes of a PropertyCustom record.</summary>
    private const int CustomHeaderSize = 5;

    /// <summary>The size in bytes of a dependency property identifier.</summary>
    private const int PropertyIdSize = 2;

    /// <summary>The namespace of the presentation options directives.</summary>
    private const string PresentationOptionsNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation/options";

    /// <summary>Converts the binary form of an enumeration value to text.</summary>
    /// <param name="bytes">The data.</param>
    /// <param name="property">The property that receives the value.</param>
    /// <returns>The name of the value.</returns>
    private static string EnumText(byte[] bytes, XamlMember property)
    {
        var type = property.Type?.UnderlyingType;
        if (type?.IsEnum != true)
        {
            throw new XamlParseException($"BAML enumeration value for {property.Name} has no enumeration type.");
        }

        var padded = new byte[sizeof(ulong)];
        Array.Copy(bytes, padded, Math.Min(bytes.Length, padded.Length));
        return Enum.ToObject(type, BitConverter.ToUInt64(padded)).ToString() ?? string.Empty;
    }

    /// <summary>Reads a collection or path from its binary form and gives its text in the invariant culture, which the type converter of the property parses.</summary>
    /// <param name="bytes">The data.</param>
    /// <param name="read">The reader of the value.</param>
    /// <returns>The text form.</returns>
    private static string GetCollectionText(byte[] bytes, Func<BinaryReader, IFormattable> read)
    {
        using var reader = new BinaryReader(new MemoryStream(bytes));
        return read(reader).ToString(null, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Resolves a property in the context of the open object.</summary>
    /// <param name="propertyId">The property identifier.</param>
    /// <returns>The member.</returns>
    private XamlMember CurrentProperty(short propertyId) => _tables.GetProperty(propertyId, _frame.XamlType, null);

    /// <summary>Handles a Property record.</summary>
    private void ProcessProperty()
    {
        CommonProcessProperty();
        _ = ReadRecordSize();
        if (_frame.XamlType?.UnderlyingType == typeof(EventSetter))
        {
            ProcessEventSetterProperty();
            return;
        }

        _writer.WriteStartMember(CurrentProperty(_reader.ReadInt16()));
        _writer.WriteValue(_reader.ReadString());
        _writer.WriteEndMember();
    }

    /// <summary>Expands a property record on an event setter into its Event and Handler members.</summary>
    private void ProcessEventSetterProperty()
    {
        var type = _frame.XamlType!;
        _writer.WriteStartMember(type.GetMember(nameof(EventSetter.Event)));
        _writer.WriteValue(QualifiedMemberName(_reader.ReadInt16()));
        _writer.WriteEndMember();
        _writer.WriteStartMember(type.GetMember(nameof(EventSetter.Handler)));
        _writer.WriteValue(_reader.ReadString());
        _writer.WriteEndMember();
    }

    /// <summary>Handles a PropertyWithConverter record.</summary>
    private void ProcessPropertyWithConverter()
    {
        CommonProcessProperty();
        _ = ReadRecordSize();
        _writer.WriteStartMember(CurrentProperty(_reader.ReadInt16()));
        _writer.WriteValue(_reader.ReadString());
        _ = _reader.ReadInt16();
        _writer.WriteEndMember();
    }

    /// <summary>Handles a PropertyCustom record.</summary>
    private void ProcessPropertyCustom()
    {
        CommonProcessProperty();
        var recordSize = ReadRecordSize();
        var property = CurrentProperty(_reader.ReadInt16());
        var serializerId = (short)(_reader.ReadInt16() & ~TypeValueMask);
        _writer.WriteStartMember(property);
        _writer.WriteValue(GetTextFromBinary(_reader.ReadBytes(recordSize - CustomHeaderSize), serializerId, property));
        _writer.WriteEndMember();
    }

    /// <summary>Converts custom serialized binary data to text.</summary>
    /// <param name="bytes">The data.</param>
    /// <param name="serializerId">The serializer identifier.</param>
    /// <param name="property">The property that receives the value.</param>
    /// <returns>The text form.</returns>
    private string GetTextFromBinary(byte[] bytes, short serializerId, XamlMember property)
    {
        if (serializerId == BooleanSerializerId)
        {
            return (bytes[0] != 0).ToString();
        }

        if (serializerId == EnumSerializerId)
        {
            return EnumText(bytes, property);
        }

        if (serializerId == BrushSerializerId)
        {
            using var reader = new BinaryReader(new MemoryStream(bytes));
            return Media.SolidColorBrush.DeserializeFrom(reader)?.ToString() ?? string.Empty;
        }

        return serializerId switch
        {
            0 or DependencyPropertySerializerId => DependencyPropertyText(bytes),
            Int32CollectionSerializerId => GetCollectionText(bytes, MS.Internal.Media.BamlBinaryValues.ReadInt32Collection),
            PathDataSerializerId => GetCollectionText(bytes, MS.Internal.Media.BamlBinaryValues.ReadStreamGeometry),
            Point3DCollectionSerializerId => GetCollectionText(bytes, MS.Internal.Media.BamlBinaryValues.ReadPoint3DCollection),
            PointCollectionSerializerId => GetCollectionText(bytes, MS.Internal.Media.BamlBinaryValues.ReadPointCollection),
            Vector3DCollectionSerializerId => GetCollectionText(bytes, MS.Internal.Media.BamlBinaryValues.ReadVector3DCollection),
            _ => throw new NotSupportedException($"BAML custom serializer {serializerId} is not supported."),
        };
    }

    /// <summary>Converts the binary form of a dependency property reference to text.</summary>
    /// <param name="bytes">The data.</param>
    /// <returns>The qualified property name.</returns>
    private string DependencyPropertyText(byte[] bytes)
    {
        if (bytes.Length == PropertyIdSize)
        {
            return QualifiedMemberName((short)(bytes[0] | (bytes[1] << 8)));
        }

        using var reader = new BinaryReader(new MemoryStream(bytes));
        var owner = _tables.GetXamlType(reader.ReadInt16());
        return $"{QualifiedTypeName(owner)}.{reader.ReadString()}";
    }

    /// <summary>Handles a PropertyWithExtension record.</summary>
    private void ProcessPropertyWithExtension()
    {
        CommonProcessProperty();
        var propertyId = _reader.ReadInt16();
        var extensionId = _reader.ReadInt16();
        var valueId = _reader.ReadInt16();
        var property = CurrentProperty(propertyId);
        var extensionType = _tables.GetXamlType((short)-(extensionId & ExtensionIdMask));
        _writer.WriteStartMember(property);
        _writer.WriteStartObject(extensionType);
        _writer.WriteStartMember(XamlLanguage.PositionalParameters);
        if ((extensionId & StaticValueMask) != 0)
        {
            WriteStaticObject(StaticMemberText(valueId));
        }
        else if ((extensionId & TypeValueMask) != 0)
        {
            WriteTypeObject(_tables.GetXamlType(valueId));
        }
        else
        {
            _writer.WriteValue(ExtensionValueText(extensionType, valueId));
        }

        _writer.WriteEndMember();
        _writer.WriteEndObject();
        _writer.WriteEndMember();
    }

    /// <summary>Gets the text of a static member reference.</summary>
    /// <param name="valueId">The member identifier.</param>
    /// <returns>The qualified member name.</returns>
    private string StaticMemberText(short valueId) => valueId < 0
        ? throw new NotSupportedException("BAML references to system resource keys are not supported.")
        : QualifiedMemberName(valueId);

    /// <summary>Gets the text argument of a markup extension record.</summary>
    /// <param name="extensionType">The extension type.</param>
    /// <param name="valueId">The identifier of the argument.</param>
    /// <returns>The argument text.</returns>
    private string ExtensionValueText(XamlType extensionType, short valueId)
    {
        var clr = extensionType.UnderlyingType;
        if (clr == typeof(TemplateBindingExtension))
        {
            return QualifiedMemberName(valueId);
        }

        if (clr == typeof(Markup.StaticExtension))
        {
            return StaticMemberText(valueId);
        }

        return clr == typeof(Markup.TypeExtension)
            ? QualifiedTypeName(_tables.GetXamlType(valueId))
            : _tables.GetString(valueId);
    }

    /// <summary>Handles a PropertyTypeReference record.</summary>
    private void ProcessPropertyTypeReference()
    {
        CommonProcessProperty();
        var property = CurrentProperty(_reader.ReadInt16());
        var type = _tables.GetXamlType(_reader.ReadInt16());
        _writer.WriteStartMember(property);
        WriteTypeObject(type);
        _writer.WriteEndMember();
    }

    /// <summary>Handles a PropertyWithStaticResourceId record.</summary>
    private void ProcessPropertyWithStaticResourceId()
    {
        CommonProcessProperty();
        var property = CurrentProperty(_reader.ReadInt16());
        var resourceId = _reader.ReadInt16();
        var resource = CurrentKeyResources()[resourceId];
        _writer.WriteStartMember(property);
        WriteStaticResourceExtension(resource);
        _writer.WriteEndMember();
    }

    /// <summary>Writes a StaticResourceExtension object for a recorded resource reference.</summary>
    /// <param name="resource">The recorded reference.</param>
    private void WriteStaticResourceExtension(object resource)
    {
        _writer.WriteStartObject(_tables.SchemaContext.GetXamlType(typeof(StaticResourceExtension)));
        _writer.WriteStartMember(XamlLanguage.PositionalParameters);
        if (resource is Baml2006OptimizedStaticResource optimized)
        {
            WriteOptimizedKey(optimized);
        }
        else
        {
            XamlServices.Transform(((Baml2006StaticResource)resource).ResourceNodeList.GetReader(), _writer, false);
        }

        _writer.WriteEndMember();
        _writer.WriteEndObject();
    }

    /// <summary>Writes the key of an optimized static resource.</summary>
    /// <param name="optimized">The resource.</param>
    private void WriteOptimizedKey(Baml2006OptimizedStaticResource optimized)
    {
        if (optimized.IsKeyStaticExtension)
        {
            WriteStaticObject(StaticMemberText(optimized.KeyId));
        }
        else if (optimized.IsKeyTypeExtension)
        {
            WriteTypeObject(_tables.GetXamlType(optimized.KeyId));
        }
        else
        {
            _writer.WriteValue(_tables.GetString(optimized.KeyId));
        }
    }

    /// <summary>Gets the static resources recorded for the current deferred entry.</summary>
    /// <returns>The resources.</returns>
    private List<object> CurrentKeyResources() => _keyList is null || _currentKey < 1
        ? throw new XamlParseException("A BAML static resource was found outside deferred content.")
        : _keyList[_currentKey - 1].StaticResources;

    /// <summary>Handles a ConstructorParametersStart record.</summary>
    private void ProcessConstructorParametersStart()
    {
        CommonProcessProperty();
        _writer.WriteStartMember(XamlLanguage.PositionalParameters);
        _frame.Member = XamlLanguage.PositionalParameters;
    }

    /// <summary>Handles a ConstructorParameterType record.</summary>
    private void ProcessConstructorParameterType() => WriteTypeObject(_tables.GetXamlType(_reader.ReadInt16()));

    /// <summary>Handles a ConstructorParametersEnd record.</summary>
    private void ProcessConstructorParametersEnd()
    {
        _writer.WriteEndMember();
        _frame.Member = null;
    }

    /// <summary>Handles the start of a complex, array, list or dictionary property.</summary>
    private void ProcessPropertyStart()
    {
        CommonProcessProperty();
        var property = CurrentProperty(_reader.ReadInt16());
        _frame.Member = property;
        _writer.WriteStartMember(property);
    }

    /// <summary>Handles the end of a complex, array or list property.</summary>
    private void ProcessPropertyEnd()
    {
        RemoveImplicitFrame();
        _frame.Member = null;
        _writer.WriteEndMember();
    }

    /// <summary>Handles the end of a dictionary property.</summary>
    private void ProcessPropertyIDictionaryEnd()
    {
        if (_bufferedItemDepth == _frame.Depth)
        {
            RestoreBufferedItem();
        }

        ProcessPropertyEnd();
    }

    /// <summary>Handles a PresentationOptionsAttribute record.</summary>
    private void ProcessPresentationOptionsAttribute()
    {
        CommonProcessProperty();
        _ = ReadRecordSize();
        var value = _reader.ReadString();
        _ = _reader.ReadInt16();
        _writer.WriteStartMember(_tables.SchemaContext.GetXamlDirective(PresentationOptionsNamespace, "Freeze"));
        _writer.WriteValue(value);
        _writer.WriteEndMember();
    }
}
