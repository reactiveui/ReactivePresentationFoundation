// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlReader.cs.
using System.Globalization;
using System.Reflection;
using System.Windows;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Turns the property records whose value is not a string into the text that the localization offers: a markup extension for a
/// type reference, an extension record or a static resource reference, and the text form of the binary value of a custom property.
/// </summary>
internal sealed class BamlPropertyValueResolver
{
    /// <summary>The mask of the extension type identifier in a PropertyWithExtension record.</summary>
    internal const int ExtensionIdMask = 0x0FFF;

    /// <summary>The flag of an extension or custom record whose value is a type.</summary>
    internal const int TypeValueFlag = 0x4000;

    /// <summary>The flag of an extension record whose value is a static member.</summary>
    internal const int StaticValueFlag = 0x2000;

    /// <summary>The name of the type of the static markup extension.</summary>
    internal const string StaticExtensionType = "System.Windows.Markup.StaticExtension";

    /// <summary>The name of the type of the template binding markup extension.</summary>
    internal const string TemplateBindingExtensionType = "System.Windows.TemplateBindingExtension";

    /// <summary>The name of the type of the dynamic resource markup extension.</summary>
    internal const string DynamicResourceExtensionType = "System.Windows.DynamicResourceExtension";

    /// <summary>The name of the type of the static resource markup extension.</summary>
    internal const string StaticResourceExtensionType = "System.Windows.StaticResourceExtension";

    /// <summary>The tag of a brush that is stored as a packed color.</summary>
    private const byte PackedBrushTag = 1;

    /// <summary>The tag of a brush that is stored as the text of a color.</summary>
    private const byte TextBrushTag = 2;

    /// <summary>The name of the type of the boolean serializer of custom properties.</summary>
    private const string BooleanSerializerName = "BooleanConverter";

    /// <summary>The name of the type of the enumeration serializer of custom properties.</summary>
    private const string EnumSerializerName = "EnumConverter";

    /// <summary>The name of the type of the brush serializer of custom properties.</summary>
    private const string BrushSerializerName = "XamlBrushSerializer";

    /// <summary>The name of the type of the integer collection serializer of custom properties.</summary>
    private const string Int32CollectionSerializerName = "XamlInt32CollectionSerializer";

    /// <summary>The name of the type of the path data serializer of custom properties.</summary>
    private const string PathDataSerializerName = "XamlPathDataSerializer";

    /// <summary>The name of the type of the serializer of the collections of three-dimensional points.</summary>
    private const string Point3DCollectionSerializerName = "XamlPoint3DCollectionSerializer";

    /// <summary>The name of the type of the point collection serializer of custom properties.</summary>
    private const string PointCollectionSerializerName = "XamlPointCollectionSerializer";

    /// <summary>The name of the type of the serializer of the collections of three-dimensional vectors.</summary>
    private const string Vector3DCollectionSerializerName = "XamlVector3DCollectionSerializer";

    /// <summary>The name of the type of the dependency property serializer of custom properties.</summary>
    private const string DependencyPropertySerializerName = "System.Windows.Markup.DependencyPropertyConverter";

    /// <summary>The definitions of the map table records of the stream.</summary>
    private readonly BamlMapTable _map;

    /// <summary>The namespace declarations of the stream.</summary>
    private readonly BamlNamespaceContext _namespaces;

    /// <summary>The keys of the deferred contents of the stream.</summary>
    private readonly BamlDeferredKeyTracker _keys;

    /// <summary>The enumeration type that the next custom property takes from the dependency property of the previous one, or null.</summary>
    private Type _pendingEnumType;

    /// <summary>Initializes a new instance of the <see cref="BamlPropertyValueResolver"/> class.</summary>
    /// <param name="map">The definitions of the map table records of the stream.</param>
    /// <param name="namespaces">The namespace declarations of the stream.</param>
    /// <param name="keys">The keys of the deferred contents of the stream.</param>
    internal BamlPropertyValueResolver(BamlMapTable map, BamlNamespaceContext namespaces, BamlDeferredKeyTracker keys)
    {
        _map = map;
        _namespaces = namespaces;
        _keys = keys;
    }

    /// <summary>Determines whether a record is one of the property records that this class gives a value to.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record is PropertyCustom, PropertyWithExtension, PropertyTypeReference or PropertyWithStaticResourceId.</returns>
    internal static bool IsValueRecord(BamlRecordType type) =>
        type is BamlRecordType.PropertyCustom or BamlRecordType.PropertyWithExtension or BamlRecordType.PropertyTypeReference
            or BamlRecordType.PropertyWithStaticResourceId;

    /// <summary>Finds the type of a dependency property or of a CLR property of a type.</summary>
    /// <param name="owner">The type that declares the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The type of the property, or null when there is no such property.</returns>
    internal static Type GetPropertyType(Type owner, string name) => FindProperty(owner, name).PropertyType;

    /// <summary>
    /// Finds a dependency property or a CLR property of a type as WPF's BAML writer does: the dependency property of that name, whose
    /// owner declares it, or else the CLR property.
    /// </summary>
    /// <param name="owner">The type that is named as the owner of the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The declaring type, the type and the member of the property; all null when there is no such property.</returns>
    internal static BamlPropertyInfo FindProperty(Type owner, string name)
    {
        var dependencyProperty = DependencyProperty.FromName(name, owner);
        if (dependencyProperty is not null)
        {
            return new(dependencyProperty.OwnerType, dependencyProperty.PropertyType, dependencyProperty);
        }

        try
        {
            var property = RPF.RuntimeTypeRegistry.GetPublicProperty(owner, name);
            return property is not null && (property.GetMethod ?? property.SetMethod)?.IsStatic != true
                ? new(property.DeclaringType ?? owner, property.PropertyType, property)
                : default;
        }
        catch (AmbiguousMatchException)
        {
            return default;
        }
    }

    /// <summary>Gets the text of the value of a property record.</summary>
    /// <param name="record">The record, which is of a type that <see cref="IsValueRecord"/> accepts.</param>
    /// <returns>The text, or null when the value cannot be written as text, which is the case for a reference to a system resource key.</returns>
    internal string GetValue(BamlRecord record) => record.Type switch
    {
        BamlRecordType.PropertyTypeReference => GetTypeValue((short)record.Numbers[1]),
        BamlRecordType.PropertyWithExtension => GetExtensionValue(record),
        BamlRecordType.PropertyWithStaticResourceId => GetStaticResourceValue(record),
        _ => GetCustomValue(record),
    };

    /// <summary>Gets the text of a boolean that a custom property stores.</summary>
    /// <param name="data">The bytes of the value.</param>
    /// <returns>"True" or "False", or null when there are no bytes.</returns>
    private static string GetBooleanValue(byte[] data)
    {
        if (data.Length == 0)
        {
            return null;
        }

        return data[0] == 1 ? bool.TrueString : bool.FalseString;
    }

    /// <summary>Gets the name of the member of an enumeration that a custom property stores.</summary>
    /// <param name="data">The bytes of the value.</param>
    /// <param name="enumType">The type of the property.</param>
    /// <returns>The text, or null when the property is not an enumeration.</returns>
    private static string GetEnumValue(byte[] data, Type enumType)
    {
        return enumType is not { IsEnum: true } || data.Length < sizeof(uint) ? null : Enum.ToObject(enumType, BitConverter.ToUInt32(data)).ToString();
    }

    /// <summary>Gets the text of a brush that a custom property stores.</summary>
    /// <param name="data">The bytes of the brush.</param>
    /// <returns>The text of the brush, such as "#FF336699".</returns>
    private static string GetBrushValue(byte[] data)
    {
        if (data.Length == 0 || data[0] is not (PackedBrushTag or TextBrushTag) || (data[0] == PackedBrushTag && data.Length < sizeof(uint) + 1))
        {
            return null;
        }

        try
        {
            using BinaryReader reader = new(new MemoryStream(data));
            return Convert.ToString(System.Windows.Media.SolidColorBrush.DeserializeFrom(reader), CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is EndOfStreamException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Gets the text of a collection or a path that a custom property stores, in the form that the type converter of the value gives in the invariant culture.</summary>
    /// <param name="serializer">The name of the serializer.</param>
    /// <param name="data">The bytes of the value.</param>
    /// <returns>The text, such as "1,2 3,4" for points, or null when the bytes are not a value of the serializer.</returns>
    private static string GetBinaryValue(string serializer, byte[] data)
    {
        try
        {
            using BinaryReader reader = new(new MemoryStream(data));
            IFormattable value = serializer switch
            {
                Int32CollectionSerializerName => MS.Internal.Media.BamlBinaryValues.ReadInt32Collection(reader),
                PathDataSerializerName => MS.Internal.Media.BamlBinaryValues.ReadStreamGeometry(reader),
                Point3DCollectionSerializerName => MS.Internal.Media.BamlBinaryValues.ReadPoint3DCollection(reader),
                PointCollectionSerializerName => MS.Internal.Media.BamlBinaryValues.ReadPointCollection(reader),
                _ => MS.Internal.Media.BamlBinaryValues.ReadVector3DCollection(reader),
            };
            return value.ToString(null, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is EndOfStreamException or FormatException or ArgumentException or OverflowException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Gets the name of a type for the text of a value.</summary>
    /// <param name="fullName">The full name of the type.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <returns>The name without namespace, with the prefix of its XML namespace when it has one.</returns>
    private string GetTypeName(string fullName, string assemblyName)
    {
        var dot = fullName.LastIndexOf('.');
        var simpleName = fullName[(dot + 1)..];
        var prefix = _namespaces.GetTypePrefix(dot < 0 ? string.Empty : fullName[..dot], assemblyName);
        return prefix.Length == 0 ? simpleName : $"{prefix}:{simpleName}";
    }

    /// <summary>Gets the name of the owner of an attribute for the text of a value.</summary>
    /// <param name="attributeId">The attribute identifier.</param>
    /// <returns>The name of the owner type, with the prefix of its XML namespace when it has one.</returns>
    private string GetOwnerName(short attributeId)
    {
        var ownerId = _map.GetAttributeOwner(attributeId);
        return GetTypeName(_map.GetTypeName(ownerId), _map.GetTypeAssemblyName(ownerId));
    }

    /// <summary>Gets the opening of a markup extension that is declared in a namespace.</summary>
    /// <param name="xmlNamespace">The XML namespace of the extension.</param>
    /// <param name="name">The name of the extension.</param>
    /// <returns>The brace, the name with its prefix and a space.</returns>
    private string GetExtensionStart(string xmlNamespace, string name)
    {
        var prefix = _namespaces.GetPrefix(xmlNamespace);
        return prefix.Length == 0 ? $"{{{name} " : $"{{{prefix}:{name} ";
    }

    /// <summary>Gets the text of a type extension.</summary>
    /// <param name="typeId">The identifier of the type.</param>
    /// <returns>The text, such as "{x:Type Button}".</returns>
    private string GetTypeValue(short typeId) =>
        $"{GetExtensionStart(BamlNamespaceContext.DefinitionNamespace, nameof(Type))}{GetTypeName(_map.GetTypeName(typeId), _map.GetTypeAssemblyName(typeId))}}}";

    /// <summary>Gets the text of a static extension.</summary>
    /// <param name="memberId">The identifier of the attribute that names the member.</param>
    /// <returns>The text, such as "{x:Static local:Colors.Accent}" or "{x:Static SystemColors.ControlBrushKey}"; null when a negative identifier names no system resource.</returns>
    private string GetStaticValue(short memberId)
    {
        var start = GetExtensionStart(BamlNamespaceContext.DefinitionNamespace, "Static");
        if (memberId >= 0)
        {
            return $"{start}{GetOwnerName(memberId)}.{_map.GetAttributeName(memberId)}}}";
        }

        if (!BamlSystemResourceKeys.TryGetStaticMember(-memberId, out var typeName, out var memberName))
        {
            return null;
        }

        var prefix = _namespaces.GetPrefix(BamlNamespaceContext.DefaultNamespace);
        return prefix.Length == 0 ? $"{start}{typeName}.{memberName}}}" : $"{start}{prefix}:{typeName}.{memberName}}}";
    }

    /// <summary>Gets the text of a template binding extension.</summary>
    /// <param name="memberId">The identifier of the attribute of the bound property; a negative identifier names a known property.</param>
    /// <returns>The text, such as "{TemplateBinding Control.Background}".</returns>
    private string GetTemplateBindingValue(short memberId)
    {
        var start = GetExtensionStart(BamlNamespaceContext.DefaultNamespace, "TemplateBinding");
        if (memberId >= 0)
        {
            return $"{start}{GetOwnerName(memberId)}.{_map.GetAttributeName(memberId)}}}";
        }

        var prefix = _namespaces.GetPrefix(BamlNamespaceContext.DefaultNamespace);
        var owner = _map.GetTypeName(_map.GetAttributeOwner(memberId));
        var ownerName = prefix.Length == 0 ? owner[(owner.LastIndexOf('.') + 1)..] : $"{prefix}:{owner[(owner.LastIndexOf('.') + 1)..]}";
        return $"{start}{ownerName}.{_map.GetAttributeName(memberId)}}}";
    }

    /// <summary>Gets the text of the key of a resource reference.</summary>
    /// <param name="flags">The flags of the record: whether the key is a type extension or a static extension.</param>
    /// <param name="valueId">The identifier of the key.</param>
    /// <returns>The key, or null for a reference to a system resource key.</returns>
    private string GetResourceKey(int flags, short valueId)
    {
        if ((flags & TypeValueFlag) != 0)
        {
            return GetTypeValue(valueId);
        }

        return (flags & StaticValueFlag) != 0 ? GetStaticValue(valueId) : _map.GetString(valueId);
    }

    /// <summary>Gets the text of a resource reference.</summary>
    /// <param name="extensionName">The name of the extension.</param>
    /// <param name="flags">The flags of the record.</param>
    /// <param name="valueId">The identifier of the key.</param>
    /// <returns>The text, or null for a reference to a system resource key.</returns>
    private string GetResourceReference(string extensionName, int flags, short valueId)
    {
        var key = GetResourceKey(flags, valueId);
        return key is null ? null : $"{GetExtensionStart(BamlNamespaceContext.DefaultNamespace, extensionName)}{key}}}";
    }

    /// <summary>Gets the text of a PropertyWithExtension record.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text, or null when the extension is unknown or refers to a system resource key.</returns>
    private string GetExtensionValue(BamlRecord record)
    {
        var field = (int)record.Numbers[1];
        var valueId = (short)record.Numbers[2];
        var extensionId = field & ExtensionIdMask;
        if (extensionId <= 0 || extensionId >= BamlKnownTypes.GetCount())
        {
            return null;
        }

        var flags = field & ~ExtensionIdMask;
        return BamlKnownTypes.GetName(extensionId) switch
        {
            StaticExtensionType => GetStaticValue(valueId),
            TemplateBindingExtensionType => GetTemplateBindingValue(valueId),
            DynamicResourceExtensionType => GetResourceReference("DynamicResource", flags, valueId),
            StaticResourceExtensionType => GetResourceReference("StaticResource", flags, valueId),
            _ => null,
        };
    }

    /// <summary>Gets the text of a PropertyWithStaticResourceId record.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text, or null when the resource is not an optimized static resource or refers to a system resource key.</returns>
    private string GetStaticResourceValue(BamlRecord record)
    {
        if (!_keys.TryGetStaticResource((short)record.Numbers[1], out var flags, out var valueId))
        {
            return null;
        }

        var keyFlags = BamlDeferredKeyTracker.IsTypeExtension(flags) ? TypeValueFlag : 0;
        keyFlags |= BamlDeferredKeyTracker.IsStaticExtension(flags) ? StaticValueFlag : 0;
        return GetResourceReference("StaticResource", keyFlags, valueId);
    }

    /// <summary>Finds the type of a property by the identifier of its attribute.</summary>
    /// <param name="attributeId">The attribute identifier.</param>
    /// <returns>The type of the property, or null when the owner or the property cannot be found.</returns>
    private Type GetPropertyType(short attributeId)
    {
        var ownerId = _map.GetAttributeOwner(attributeId);
        var owner = BamlNamespaceContext.FindType(_map.GetTypeAssemblyName(ownerId), _map.GetTypeName(ownerId));
        return owner is null ? null : GetPropertyType(owner, _map.GetAttributeName(attributeId));
    }

    /// <summary>Gets the text of a custom property record.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The text, or null when the serializer of the record is not one that is read.</returns>
    private string GetCustomValue(BamlRecord record)
    {
        var serializerId = (int)record.Numbers[1] & ~TypeValueFlag;
        if (serializerId <= 0 || serializerId >= BamlKnownTypes.GetCount())
        {
            return null;
        }

        var serializer = BamlKnownTypes.GetName(serializerId);
        if (serializer == DependencyPropertySerializerName)
        {
            return GetDependencyPropertyValue(record);
        }

        var enumType = _pendingEnumType;
        _pendingEnumType = null;
        return serializer switch
        {
            BooleanSerializerName => GetBooleanValue(record.Data),
            EnumSerializerName => GetEnumValue(record.Data, enumType ?? GetPropertyType(record.FirstId)),
            BrushSerializerName => GetBrushValue(record.Data),
            Int32CollectionSerializerName or PathDataSerializerName or Point3DCollectionSerializerName or PointCollectionSerializerName
                or Vector3DCollectionSerializerName => GetBinaryValue(serializer, record.Data),
            _ => null,
        };
    }

    /// <summary>Gets the text of a dependency property that a custom property stores, such as the property of a setter.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The name of the owner and the property, or null when the record has no data.</returns>
    private string GetDependencyPropertyValue(BamlRecord record)
    {
        var data = record.Data;
        if (data.Length < sizeof(short))
        {
            return null;
        }

        var id = BitConverter.ToInt16(data);
        string ownerName;
        string assemblyName;
        string propertyName;
        if ((record.Numbers[1] & TypeValueFlag) != 0 || data.Length > sizeof(short))
        {
            using BinaryReader reader = new(new MemoryStream(data, sizeof(short), data.Length - sizeof(short)));
            propertyName = reader.ReadString();
            ownerName = _map.GetTypeName(id);
            assemblyName = _map.GetTypeAssemblyName(id);
        }
        else
        {
            var ownerId = _map.GetAttributeOwner(id);
            propertyName = _map.GetAttributeName(id);
            ownerName = _map.GetTypeName(ownerId);
            assemblyName = _map.GetTypeAssemblyName(ownerId);
        }

        var owner = BamlNamespaceContext.FindType(assemblyName, ownerName);
        var propertyType = owner is null ? null : GetPropertyType(owner, propertyName);
        _pendingEnumType = propertyType is { IsEnum: true } ? propertyType : null;
        var dot = ownerName.LastIndexOf('.');
        var prefix = _namespaces.GetMappedPrefix(dot < 0 ? string.Empty : ownerName[..dot], assemblyName);
        var simpleName = ownerName[(dot + 1)..];
        return string.IsNullOrEmpty(prefix) ? $"{simpleName}.{propertyName}" : $"{prefix}:{simpleName}.{propertyName}";
    }
}

#nullable restore annotations
