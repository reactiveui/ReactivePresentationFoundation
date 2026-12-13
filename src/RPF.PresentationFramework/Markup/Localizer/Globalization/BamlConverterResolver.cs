// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlMapTable.cs
// (GetCustomConverter, GetKnownConverterTypeFromType and GetKnownConverterTypeFromPropName), XamlTypeMapper.cs (GetTypeConverterType and
// GetPropertyConverterType) and src/Microsoft.DotNet.Wpf/src/Shared/System/Windows/Markup/TypeConverterHelper.cs.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Windows;
using RPF;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Finds the type converter that WPF's BAML writer records for the value of a property that has no binary serializer, which is
/// written as a <c>PropertyWithConverter</c> record: the converter that a known property of a known type has, the converter that an
/// attribute of the property names, the converter that a known type has, the converter that an attribute of the type names, and the
/// converter of the core types and of enumerations, in that order.
/// </summary>
/// <remarks>
/// The attributes are read through reflection, so they are consulted only while reflection discovery is on; the known properties and
/// types and the core types are found without it.
/// </remarks>
internal sealed class BamlConverterResolver
{
    /// <summary>The flags of the members that a property is searched in for its converter attribute, as <c>GetMemberInfoForPropertyConverter</c> searches them.</summary>
    private const BindingFlags MemberSearch =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

    /// <summary>The prefix of the method that gets an attached property.</summary>
    private const string GetPrefix = "Get";

    /// <summary>The length of the prefix of the method that gets or sets an attached property.</summary>
    private const int AccessorPrefixLength = 3;

    /// <summary>The number of parameters of the method that gets an attached property.</summary>
    private const int GetterParameterCount = 1;

    /// <summary>The name of the converter of dates in the table of known types.</summary>
    private const string DateTimeConverterName = "DateTimeConverter2";

    /// <summary>The converters of the core types in the order in which WPF looks at them, which an enumeration precedes.</summary>
    private static readonly (Type Type, string Converter)[] s_coreConverters =
    [
        (typeof(int), nameof(Int32Converter)),
        (typeof(short), nameof(Int16Converter)),
        (typeof(long), nameof(Int64Converter)),
        (typeof(uint), nameof(UInt32Converter)),
        (typeof(ushort), nameof(UInt16Converter)),
        (typeof(ulong), nameof(UInt64Converter)),
        (typeof(bool), nameof(BooleanConverter)),
        (typeof(double), nameof(DoubleConverter)),
        (typeof(float), nameof(SingleConverter)),
        (typeof(byte), nameof(ByteConverter)),
        (typeof(sbyte), nameof(SByteConverter)),
        (typeof(char), nameof(CharConverter)),
        (typeof(decimal), nameof(DecimalConverter)),
        (typeof(TimeSpan), nameof(TimeSpanConverter)),
        (typeof(Guid), nameof(GuidConverter)),
        (typeof(string), nameof(StringConverter)),
        (typeof(CultureInfo), nameof(CultureInfoConverter)),
        (typeof(Type), BamlKnownConverters.TypeTypeConverterName),
        (typeof(DateTime), DateTimeConverterName),
    ];

    /// <summary>The converters that were found for a property, which a document asks for again for each element.</summary>
    private readonly Dictionary<(Type Declaring, Type PropertyType, string Name), BamlConverterName> _properties = [];

    /// <summary>The converters that were found for a type.</summary>
    private readonly Dictionary<Type, BamlConverterName> _types = [];

    /// <summary>Gets the name that the table of known types gives a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The name, or null when the type is not a known type.</returns>
    internal static string GetKnownName(Type type)
    {
        var fullName = type.FullName;
        if (fullName is not null && BamlMapTable.TryGetKnownTypeId(fullName, out _))
        {
            return fullName;
        }

        // The types of the core libraries are known by their simple names.
        return type.Namespace is "System" or "System.ComponentModel" or "System.Globalization" or "System.Windows.Markup"
            && BamlMapTable.TryGetKnownTypeId(type.Name, out _)
            ? type.Name
            : null;
    }

    /// <summary>Finds the converter of a property.</summary>
    /// <param name="declaringType">The type that declares the property, or the owner of the dependency property; null for a property that is not found.</param>
    /// <param name="propertyType">The type of the property, or null when it is not known.</param>
    /// <param name="member">The dependency property, the property or the accessor of an attached property, or null.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The converter, which is empty when the property has none.</returns>
    internal BamlConverterName Resolve(Type declaringType, Type propertyType, object member, string name)
    {
        // WPF does not look for a converter when the declaring type or the type of the property is not known.
        if (declaringType is null || propertyType is null)
        {
            return default;
        }

        var key = (declaringType, propertyType, name);
        if (_properties.TryGetValue(key, out var found))
        {
            return found;
        }

        found = FindPropertyConverter(declaringType, propertyType, member, name);
        _properties[key] = found;
        return found;
    }

    /// <summary>Describes a converter type as the map table names it.</summary>
    /// <param name="type">The type of the converter.</param>
    /// <returns>The name of the converter; a known type has no assembly.</returns>
    private static BamlConverterName Describe(Type type)
    {
        var known = GetKnownName(type);
        return known is not null ? new(string.Empty, known) : new(type.Assembly.FullName ?? string.Empty, type.FullName ?? type.Name);
    }

    /// <summary>Gets the name of a known converter.</summary>
    /// <param name="knownName">The name in the table of known types.</param>
    /// <returns>The name of the converter.</returns>
    private static BamlConverterName Known(string knownName) => new(string.Empty, knownName);

    /// <summary>Determines whether an assembly is one of the framework assemblies, whose properties are not searched for a converter attribute.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>Whether the assembly is PresentationFramework, PresentationCore or WindowsBase.</returns>
    private static bool IsFrameworkAssembly(Assembly assembly)
    {
        var name = assembly.GetName().Name;
        return name is not null
            && (name.StartsWith("PresentationFramework", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("PresentationCore", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("WindowsBase", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Finds the member that carries the attributes of a property, as WPF's <c>GetMemberInfoForPropertyConverter</c> does.</summary>
    /// <param name="member">The dependency property, the property or the accessor of an attached property.</param>
    /// <returns>The property, or the getter of an attached property, or null.</returns>
    [RequiresUnreferencedCode("The accessors of a property are found by name, which needs its owner's public and non-public members.")]
    private static MemberInfo GetAttributeMember(object member)
    {
        if (member is DependencyProperty property)
        {
            // The property of a dependency property is its wrapper on the owner, or else the getter of an attached property.
            return (MemberInfo)property.OwnerType.GetProperty(property.Name, MemberSearch)
                ?? property.OwnerType.GetMethod($"{GetPrefix}{property.Name}", MemberSearch);
        }

        if (member is not MethodInfo method)
        {
            return member as MemberInfo;
        }

        // The setter of an attached property stands for its getter.
        return method.GetParameters().Length == GetterParameterCount || method.Name.Length <= AccessorPrefixLength
            ? method
            : method.DeclaringType?.GetMethod($"{GetPrefix}{method.Name[AccessorPrefixLength..]}", MemberSearch);
    }

    /// <summary>Gets the converter that an attribute of a member names.</summary>
    /// <param name="member">The dependency property, the property or the accessor of an attached property.</param>
    /// <returns>The converter type, or null when there is no attribute or reflection discovery is off.</returns>
    private static Type GetMemberConverterType(object member)
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            var info = GetAttributeMember(member);
            return info is null ? null : ReadConverterType(info.GetCustomAttributes(typeof(TypeConverterAttribute), false));
        }

        return null;
    }

    /// <summary>Gets the converter that an attribute of a type, or of its nearest base type that has one, names.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The converter type, which is public, or null.</returns>
    private static Type GetTypeConverterType(Type type) =>
        RuntimeTypeRegistry.ReflectionFallbackEnabled
            ? ReadConverterType(type.GetCustomAttributes(typeof(TypeConverterAttribute), true))
            : null;

    /// <summary>Reads the converter type of the attributes that a member has.</summary>
    /// <param name="attributes">The attributes.</param>
    /// <returns>The converter type, or null when there is none or it is not public.</returns>
    private static Type ReadConverterType(object[] attributes)
    {
        if (attributes.Length == 0 || attributes[0] is not TypeConverterAttribute attribute)
        {
            return null;
        }

        var converterType = XamlAttributeTypeNameRegistry.Resolve(attribute.ConverterTypeName);
        return converterType is not null && IsPublicType(converterType) ? converterType : null;
    }

    /// <summary>Determines whether a type is public, which a nested type is when every type that declares it is.</summary>
    /// <param name="type">The type.</param>
    /// <returns>Whether the type is public.</returns>
    private static bool IsPublicType(Type type)
    {
        var current = type;
        while (current.IsNestedPublic && current.DeclaringType is { } declaring)
        {
            current = declaring;
        }

        return current.IsPublic;
    }

    /// <summary>Gets the converter that WPF gives the core types and the enumerations, which it uses when nothing else names one.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The converter, which is empty for any other type.</returns>
    private static BamlConverterName GetCoreConverter(Type type)
    {
        if (type.IsEnum)
        {
            return Known(nameof(EnumConverter));
        }

        for (var index = 0; index < s_coreConverters.Length; index++)
        {
            if (s_coreConverters[index].Type.IsAssignableFrom(type))
            {
                return Known(s_coreConverters[index].Converter);
            }
        }

        return default;
    }

    /// <summary>Finds the converter of the values of a type other than <see cref="Type"/>.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The converter, which is empty when the type has none.</returns>
    private static BamlConverterName FindTypeConverter(Type type)
    {
        if (GetKnownName(type) is { } typeName && BamlKnownConverters.TryGetTypeConverter(typeName, out var knownName))
        {
            return Known(knownName);
        }

        return GetTypeConverterType(type) is { } converterType ? Describe(converterType) : GetCoreConverter(type);
    }

    /// <summary>Finds the converter of a property that has not been looked up.</summary>
    /// <param name="declaringType">The type that declares the property.</param>
    /// <param name="propertyType">The type of the property.</param>
    /// <param name="member">The dependency property, the property or the accessor of an attached property, or null.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The converter, which is empty when the property has none.</returns>
    private BamlConverterName FindPropertyConverter(Type declaringType, Type propertyType, object member, string name)
    {
        // The converter that a known property of a known type has, such as the length converter of a width.
        var ownerName = GetKnownName(declaringType);
        if (ownerName is not null && BamlKnownConverters.TryGetPropertyConverter(ownerName, name, out var knownName))
        {
            return Known(knownName);
        }

        // The converter that an attribute of the property names, which WPF does not read on its own assemblies.
        var memberConverter = member is not null && !IsFrameworkAssembly(declaringType.Assembly) ? GetMemberConverterType(member) : null;
        return memberConverter is not null ? Describe(memberConverter) : GetTypeConverter(propertyType);
    }

    /// <summary>Finds the converter of the values of a type.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The converter, which is empty when the type has none.</returns>
    private BamlConverterName GetTypeConverter(Type type)
    {
        if (_types.TryGetValue(type, out var found))
        {
            return found;
        }

        found = type == typeof(Type) ? Known(BamlKnownConverters.TypeTypeConverterName) : FindTypeConverter(type);

        _types[type] = found;
        return found;
    }
}

#nullable restore annotations
