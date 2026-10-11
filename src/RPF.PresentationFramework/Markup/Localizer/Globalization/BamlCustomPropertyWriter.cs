// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlWriter.cs
// (WriteProperty), BamlRecordWriter.cs (WriteProperty) and BamlRecords.cs (BamlPropertyCustomWriteInfoRecord.WriteRecordData).
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using MS.Internal.Media;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Writes the value of a changed property as the <c>PropertyCustom</c> record that WPF's BAML writer writes for it: the compact binary
/// form of a boolean, an enumeration, a brush, a dependency property, a collection or path data, in place of the text that the loader
/// would convert.
/// </summary>
internal sealed class BamlCustomPropertyWriter
{
    /// <summary>The name of the type of the boolean serializer.</summary>
    private const string BooleanSerializerName = "BooleanConverter";

    /// <summary>The name of the type of the enumeration serializer.</summary>
    private const string EnumSerializerName = "EnumConverter";

    /// <summary>The name of the type of the brush serializer.</summary>
    private const string BrushSerializerName = "XamlBrushSerializer";

    /// <summary>The name of the type of the integer collection serializer.</summary>
    private const string Int32CollectionSerializerName = "XamlInt32CollectionSerializer";

    /// <summary>The name of the type of the path data serializer.</summary>
    private const string PathDataSerializerName = "XamlPathDataSerializer";

    /// <summary>The name of the type of the serializer of the collections of three-dimensional points.</summary>
    private const string Point3DCollectionSerializerName = "XamlPoint3DCollectionSerializer";

    /// <summary>The name of the type of the point collection serializer.</summary>
    private const string PointCollectionSerializerName = "XamlPointCollectionSerializer";

    /// <summary>The name of the type of the serializer of the collections of three-dimensional vectors.</summary>
    private const string Vector3DCollectionSerializerName = "XamlVector3DCollectionSerializer";

    /// <summary>The name of the type of the dependency property serializer.</summary>
    private const string DependencyPropertySerializerName = "System.Windows.Markup.DependencyPropertyConverter";

    /// <summary>The tree whose map table and namespace declarations resolve the names of the values.</summary>
    private readonly BamlTree _tree;

    /// <summary>The properties that were looked up, which a document repeats for each element, by the assembly, the owner and the name.</summary>
    private readonly Dictionary<(string Assembly, string Owner, string Name), BamlPropertyInfo> _properties = [];

    /// <summary>The stream that the binary forms are written to, reused for each value.</summary>
    private MemoryStream _stream;

    /// <summary>The writer over <see cref="_stream"/>.</summary>
    private BinaryWriter _writer;

    /// <summary>The dependency property that the last property named, which types the value of the next property, or null.</summary>
    private DependencyProperty _pendingProperty;

    /// <summary>Initializes a new instance of the <see cref="BamlCustomPropertyWriter"/> class.</summary>
    /// <param name="tree">The tree.</param>
    internal BamlCustomPropertyWriter(BamlTree tree) => _tree = tree;

    /// <summary>The kinds of binary form that a property value takes.</summary>
    private enum Kind
    {
        /// <summary>The value has no binary form.</summary>
        None,

        /// <summary>The value is a boolean.</summary>
        Boolean,

        /// <summary>The value is a member of an enumeration.</summary>
        Enum,

        /// <summary>The value is a brush.</summary>
        Brush,

        /// <summary>The value is a collection of integers.</summary>
        Int32Collection,

        /// <summary>The value is path data.</summary>
        PathData,

        /// <summary>The value is a collection of three-dimensional points.</summary>
        Point3DCollection,

        /// <summary>The value is a collection of points.</summary>
        PointCollection,

        /// <summary>The value is a collection of three-dimensional vectors.</summary>
        Vector3DCollection,

        /// <summary>The value is a dependency property.</summary>
        DependencyProperty,
    }

    /// <summary>Gets the resolver of the type converters of the values that have no binary form.</summary>
    internal BamlConverterResolver Converters { get; } = new();

    /// <summary>Finds the type that owns a property.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type, which is empty for a property that is created and whose owner the document does not use.</param>
    /// <param name="ownerTypeFullName">The full name of the type.</param>
    /// <returns>The type, or null when it cannot be loaded.</returns>
    internal static Type FindOwnerType(string assemblyName, string ownerTypeFullName) =>
        BamlNamespaceContext.FindType(string.IsNullOrEmpty(assemblyName) ? BamlMapTable.GetKnownAssemblyName(ownerTypeFullName) : assemblyName, ownerTypeFullName);

    /// <summary>
    /// Follows a property that is written as it was read: when it names a dependency property, as the property of a setter does, the next
    /// property is typed by it, and any other property that is not an extension ends that.
    /// </summary>
    /// <param name="record">The record of the property.</param>
    /// <param name="text">The text of the value of the property.</param>
    internal void Observe(BamlRecord record, string text)
    {
        if (record.Type is not (BamlRecordType.Property or BamlRecordType.PropertyCustom or BamlRecordType.PropertyWithConverter))
        {
            return;
        }

        _pendingProperty = record.Type == BamlRecordType.PropertyCustom && GetKind(record) == Kind.DependencyProperty
            ? GetDependencyProperty(text)
            : null;
    }

    /// <summary>Finds the identifier of the type of a converter, defining the type when the stream does not know it.</summary>
    /// <param name="converter">The converter, which is not empty.</param>
    /// <param name="output">The records that receive the definitions.</param>
    /// <returns>The type identifier; a converter that is a known type has a negative one.</returns>
    internal short EnsureConverterType(in BamlConverterName converter, List<BamlRecord> output) =>
        _tree.MapTable.EnsureType(converter.AssemblyName, converter.TypeFullName, null, output);

    /// <summary>Writes a property whose value has a binary form, or else a type converter that WPF records for it.</summary>
    /// <param name="output">The records that receive the property record and the map table records that it needs.</param>
    /// <param name="record">The record that the property was read from, or null for a property that is created.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="text">The value, which is not a markup extension.</param>
    /// <returns>Whether the property was written, which it is when the value has a binary form or a type converter and the type of the property is known.</returns>
    /// <exception cref="XamlParseException">The text is not a valid value of the property.</exception>
    internal bool TryWrite(
        List<BamlRecord> output,
        BamlRecord record,
        short attributeId,
        string assemblyName,
        string ownerTypeFullName,
        string propertyName,
        string text)
    {
        var property = ResolveProperty(assemblyName, ownerTypeFullName, propertyName, text, out var name);
        var valueType = property.PropertyType;

        // The record that the compiler wrote tells which serializer the property has; a property that has none or is created is
        // given the serializer that its type has.
        var kind = record is { Type: BamlRecordType.PropertyCustom } ? GetKind(record) : GetKind(valueType);

        // A serializer that is not one of these keeps its record; any other value is converted by the converter that WPF finds.
        return kind == Kind.None
            ? record is not { Type: BamlRecordType.PropertyCustom }
                && TryWriteConverter(output, attributeId, Converters.Resolve(property.DeclaringType, valueType, property.Member, name), text)
            : (kind != Kind.Enum || valueType is { IsEnum: true }) && WriteKind(output, attributeId, kind, valueType, text);
    }

    /// <summary>
    /// Writes the property of a markup extension whose value has a binary form, which depends on the type of the property alone: the
    /// property is not read from a record and does not follow a dependency property that types its value.
    /// </summary>
    /// <param name="output">The records that receive the property record and the map table records that it needs.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="propertyType">The type of the property, or null when it is not known.</param>
    /// <param name="converter">The type converter that WPF finds for the property, which is empty when it has none.</param>
    /// <param name="text">The value, which is not a markup extension.</param>
    /// <returns>Whether the property was written.</returns>
    /// <exception cref="XamlParseException">The text is not a valid value of the property.</exception>
    internal bool TryWriteExtensionProperty(List<BamlRecord> output, short attributeId, Type propertyType, in BamlConverterName converter, string text)
    {
        var kind = propertyType is null ? Kind.None : GetKind(propertyType);
        return kind == Kind.None
            ? TryWriteConverter(output, attributeId, converter, text)
            : WriteKind(output, attributeId, kind, propertyType, text);
    }

    /// <summary>Gets the kind of a record that the compiler wrote.</summary>
    /// <param name="record">The PropertyCustom record.</param>
    /// <returns>The kind that its serializer stands for.</returns>
    private static Kind GetKind(BamlRecord record)
    {
        var serializerId = (int)record.Numbers[1] & ~BamlPropertyValueResolver.TypeValueFlag;
        return serializerId <= 0 || serializerId >= BamlKnownTypes.GetCount() ? Kind.None : GetKind(BamlKnownTypes.GetName(serializerId));
    }

    /// <summary>Gets the kind that a serializer stands for.</summary>
    /// <param name="serializerName">The name of the type of the serializer.</param>
    /// <returns>The kind.</returns>
    private static Kind GetKind(string serializerName) => serializerName switch
    {
        BooleanSerializerName => Kind.Boolean,
        EnumSerializerName => Kind.Enum,
        BrushSerializerName => Kind.Brush,
        Int32CollectionSerializerName => Kind.Int32Collection,
        PathDataSerializerName => Kind.PathData,
        Point3DCollectionSerializerName => Kind.Point3DCollection,
        PointCollectionSerializerName => Kind.PointCollection,
        Vector3DCollectionSerializerName => Kind.Vector3DCollection,
        DependencyPropertySerializerName => Kind.DependencyProperty,
        _ => Kind.None,
    };

    /// <summary>Gets the kind of binary form that the type of a property has, as WPF's map table gives it before it looks for a type converter.</summary>
    /// <param name="type">The type of the property.</param>
    /// <returns>The kind, which is none for an enumeration because a type converter of the enumeration takes precedence over the serializer.</returns>
    private static Kind GetKind(Type type)
    {
        if (type == typeof(bool))
        {
            return Kind.Boolean;
        }

        if (type == typeof(DependencyProperty))
        {
            return Kind.DependencyProperty;
        }

        // WPF compares with the exact types, so a property of a derived brush type has no serializer.
        if (type == typeof(Brush))
        {
            return Kind.Brush;
        }

        if (type == typeof(Geometry) || type == typeof(StreamGeometry))
        {
            return Kind.PathData;
        }

        if (type == typeof(Point3DCollection))
        {
            return Kind.Point3DCollection;
        }

        if (type == typeof(Vector3DCollection))
        {
            return Kind.Vector3DCollection;
        }

        if (type == typeof(PointCollection))
        {
            return Kind.PointCollection;
        }

        return type == typeof(Int32Collection) ? Kind.Int32Collection : Kind.None;
    }

    /// <summary>Creates the exception for a text that is not a valid value.</summary>
    /// <param name="text">The text.</param>
    /// <param name="valueType">The type of the value, or null.</param>
    /// <param name="kind">The kind of the value.</param>
    /// <returns>The exception.</returns>
    private static XamlParseException CreateConversionException(string text, Type valueType, Kind kind) =>
        new($"Cannot convert string value '{text}' to type '{valueType?.Name ?? kind.ToString()}'.");

    /// <summary>Gets the name of the serializer type of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The name of the type among the known types.</returns>
    private static string GetSerializerName(Kind kind) => kind switch
    {
        Kind.Boolean => BooleanSerializerName,
        Kind.Enum => EnumSerializerName,
        Kind.Brush => BrushSerializerName,
        Kind.Int32Collection => Int32CollectionSerializerName,
        Kind.PathData => PathDataSerializerName,
        Kind.Point3DCollection => Point3DCollectionSerializerName,
        Kind.PointCollection => PointCollectionSerializerName,
        Kind.Vector3DCollection => Vector3DCollectionSerializerName,
        _ => DependencyPropertySerializerName,
    };

    /// <summary>Writes the binary form of a value.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="kind">The kind of the value.</param>
    /// <param name="valueType">The enumeration type of an enumeration value.</param>
    /// <param name="text">The text of the value.</param>
    /// <returns>Whether the text was converted.</returns>
    private static bool WriteValue(BinaryWriter writer, Kind kind, Type valueType, string text) => kind switch
    {
        Kind.Boolean => BamlBinaryEncoder.WriteBoolean(writer, text),
        Kind.Enum => BamlBinaryEncoder.WriteEnum(writer, valueType, text),
        Kind.Brush => SolidColorBrush.SerializeOn(writer, text.Trim()),
        Kind.Int32Collection => BamlBinaryEncoder.WriteInt32Collection(writer, text),
        Kind.PathData => WritePathData(writer, text),
        Kind.Point3DCollection => BamlBinaryEncoder.WritePoint3DCollection(writer, text),
        Kind.PointCollection => BamlBinaryEncoder.WritePointCollection(writer, text),
        _ => BamlBinaryEncoder.WriteVector3DCollection(writer, text),
    };

    /// <summary>Writes path data.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The path data.</param>
    /// <returns>Always true.</returns>
    private static bool WritePathData(BinaryWriter writer, string text)
    {
        BamlPathMiniLanguageParser.Write(writer, text);
        return true;
    }

    /// <summary>Writes the record of a property whose value has a binary form.</summary>
    /// <param name="output">The records that receive the property record and the map table records that it needs.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="kind">The kind of binary form.</param>
    /// <param name="valueType">The type that decides the form of the value.</param>
    /// <param name="text">The value.</param>
    /// <returns>Whether the property was written.</returns>
    private bool WriteKind(List<BamlRecord> output, short attributeId, Kind kind, Type valueType, string text)
    {
        var stream = _stream ??= new();
        stream.SetLength(0);
        var writer = _writer ??= new(stream);
        if (kind == Kind.DependencyProperty)
        {
            return TryWriteDependencyProperty(output, attributeId, text);
        }

        if (!WriteValue(writer, kind, valueType, text))
        {
            throw CreateConversionException(text, valueType, kind);
        }

        writer.Flush();
        output.Add(CreateRecord(output, attributeId, GetSerializerName(kind), 0, stream.ToArray()));
        return true;
    }

    /// <summary>Finds a property, which the lookup of the owner type and of the property makes costly, once for each property.</summary>
    /// <param name="assemblyName">The full name of the assembly of the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the owner type.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>The property, which has no types when the owner or the property cannot be found.</returns>
    private BamlPropertyInfo FindProperty(string assemblyName, string ownerTypeFullName, string propertyName)
    {
        var key = (assemblyName, ownerTypeFullName, propertyName);
        if (_properties.TryGetValue(key, out var property))
        {
            return property;
        }

        var ownerType = FindOwnerType(assemblyName, ownerTypeFullName);
        property = ownerType is null ? default : BamlPropertyValueResolver.FindProperty(ownerType, propertyName);
        _properties[key] = property;
        return property;
    }

    /// <summary>
    /// Finds the property whose type decides the form of a value. A property that is a dependency property types the value that follows
    /// it, and a property that is not is typed by the dependency property before it, as WPF's BAML writer types the value of a setter.
    /// </summary>
    /// <param name="assemblyName">The full name of the assembly of the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the owner type.</param>
    /// <param name="propertyName">The name of the property that is written.</param>
    /// <param name="text">The text of the value of the property.</param>
    /// <param name="name">Receives the name that the converter of the value is found by.</param>
    /// <returns>The property of the value.</returns>
    private BamlPropertyInfo ResolveProperty(string assemblyName, string ownerTypeFullName, string propertyName, string text, out string name)
    {
        var previous = _pendingProperty;
        var property = FindProperty(assemblyName, ownerTypeFullName, propertyName);
        var isDependencyProperty = property.PropertyType == typeof(DependencyProperty);
        _pendingProperty = isDependencyProperty ? GetDependencyProperty(text) : null;
        if (!isDependencyProperty && previous is not null)
        {
            name = previous.Name;
            return new(previous.OwnerType, previous.PropertyType, previous);
        }

        name = propertyName;
        return property;
    }

    /// <summary>Writes the record of a property whose value is converted by a type converter when the stream is loaded.</summary>
    /// <param name="output">The records that receive the definition of the converter type and the record.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="converter">The converter.</param>
    /// <param name="text">The value.</param>
    /// <returns>Whether the property was written, which it is when it has a converter.</returns>
    private bool TryWriteConverter(List<BamlRecord> output, short attributeId, in BamlConverterName converter, string text)
    {
        if (converter.IsEmpty)
        {
            return false;
        }

        output.Add(BamlRecord.Create(BamlRecordType.PropertyWithConverter, [attributeId, EnsureConverterType(converter, output)], text));
        return true;
    }

    /// <summary>Creates a PropertyCustom record.</summary>
    /// <param name="output">The records that receive the definition of the serializer type when the stream does not define it.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="serializerName">The name of the serializer type.</param>
    /// <param name="flags">The flags that are written with the serializer identifier.</param>
    /// <param name="data">The bytes that follow the two fields.</param>
    /// <returns>The record.</returns>
    private BamlRecord CreateRecord(List<BamlRecord> output, short attributeId, string serializerName, int flags, byte[] data)
    {
        // The serializers are known types, so their identifiers are negative in the map table and positive in the record.
        var serializerId = -_tree.MapTable.EnsureType(string.Empty, serializerName, output);
        var record = BamlRecord.Create(BamlRecordType.PropertyCustom, [attributeId, serializerId | flags]);
        record.SetData(data);
        return record;
    }

    /// <summary>Writes the record of a property whose value is a dependency property.</summary>
    /// <param name="output">The records that receive the record and the map table records that it needs.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="text">The text of the value, such as "Button.Width" or "local:Owner.Name".</param>
    /// <returns>Whether the dependency property was found.</returns>
    private bool TryWriteDependencyProperty(List<BamlRecord> output, short attributeId, string text)
    {
        if (!TryFindDependencyProperty(text, out var assemblyName, out var typeFullName, out var property))
        {
            return false;
        }

        // A known property of a known owner is written as its identifier; any other as the identifier of the owner and the name.
        var typeId = _tree.EnsureType(assemblyName, typeFullName, output);
        var writer = _writer;
        string memberName = null;
        if (typeId < 0 && BamlMapTable.TryGetKnownAttributeId(typeId, property.Name, out var known))
        {
            writer.Write(known);
        }
        else
        {
            writer.Write(typeId);
            writer.Write(property.Name);
            memberName = property.Name;
        }

        writer.Flush();
        var flags = memberName is null ? 0 : BamlPropertyValueResolver.TypeValueFlag;
        output.Add(CreateRecord(output, attributeId, DependencyPropertySerializerName, flags, _stream.ToArray()));
        return true;
    }

    /// <summary>Gets the dependency property that a text names.</summary>
    /// <param name="text">The text, such as "Button.Width".</param>
    /// <returns>The property, or null when the text names no dependency property.</returns>
    private DependencyProperty GetDependencyProperty(string text) =>
        text is not null && TryFindDependencyProperty(text, out _, out _, out var property) ? property : null;

    /// <summary>Finds the dependency property that a text names.</summary>
    /// <param name="text">The text: the type with its optional prefix, a dot and the name of the property.</param>
    /// <param name="assemblyName">Receives the full name of the assembly of the owner type, as the stream names it.</param>
    /// <param name="typeFullName">Receives the full name of the owner type.</param>
    /// <param name="property">Receives the property.</param>
    /// <returns>Whether the text names a dependency property of a type that could be loaded.</returns>
    private bool TryFindDependencyProperty(string text, out string assemblyName, out string typeFullName, out DependencyProperty property)
    {
        assemblyName = null;
        typeFullName = null;
        property = null;
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        var prefix = colon < 0 ? string.Empty : text[..colon];
        var name = text[(colon + 1)..];

        // The name is split at the last dot, so that the owner may be a nested type.
        var dot = name.LastIndexOf('.');
        if (dot <= 0 || dot == name.Length - 1 || !_tree.Namespaces.TryResolveType(prefix, name[..dot], out assemblyName, out typeFullName))
        {
            return false;
        }

        var ownerType = BamlNamespaceContext.FindType(assemblyName, typeFullName);
        property = ownerType is null ? null : DependencyProperty.FromName(name[(dot + 1)..], ownerType);
        return property is not null;
    }
}

#nullable restore annotations
