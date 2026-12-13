// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Xaml;

namespace RPF.Baml;

/// <summary>
/// Resolves the assembly, type, attribute and string identifiers of a BAML stream to names and back, and allocates identifiers for
/// names that the stream does not define yet.
/// </summary>
internal sealed class BamlMapTable
{
    /// <summary>The identifier of the known string "Name".</summary>
    internal const short NameStringId = -1;

    /// <summary>The identifier of the known string "Uid".</summary>
    internal const short UidStringId = -2;

    /// <summary>The mask of the assembly identifier in the second field of a type record.</summary>
    internal const int AssemblyIdMask = 0x0FFF;

    /// <summary>The flag in the second field of a type record that marks a type that is not public, as WPF stores it in the upper four bits of the assembly identifier.</summary>
    internal const int InternalTypeFlag = 0x1000;

    /// <summary>The name of the known serializer of styles.</summary>
    private const string StyleSerializerName = "XamlStyleSerializer";

    /// <summary>The name of the known serializer of templates.</summary>
    private const string TemplateSerializerName = "XamlTemplateSerializer";

    /// <summary>The name of the known string "Name".</summary>
    private const string NameString = "Name";

    /// <summary>The name of the known string "Uid".</summary>
    private const string UidString = "Uid";

    /// <summary>The separator of the owner and the property in the name of a known property.</summary>
    private const char PropertySeparator = '_';

    /// <summary>The separator between the parts of a lookup key.</summary>
    private const char KeySeparator = '|';

    /// <summary>The assemblies that hold the known types.</summary>
    private static readonly Assembly[] s_knownAssemblies = CreateKnownAssemblies();

    /// <summary>Maps the full name of a known type to its identifier.</summary>
    private static readonly Lazy<Dictionary<string, short>> s_knownTypeIds = new(CreateKnownTypeIds);

    /// <summary>Maps the owner identifier and the name of a known property to its identifier.</summary>
    private static readonly Lazy<Dictionary<string, short>> s_knownAttributeIds = new(CreateKnownAttributeIds);

    /// <summary>The assembly full names by identifier.</summary>
    private readonly Dictionary<short, string> _assemblies = [];

    /// <summary>The assembly identifiers by full name.</summary>
    private readonly Dictionary<string, short> _assemblyIds = [];

    /// <summary>The types by identifier.</summary>
    private readonly Dictionary<short, TypeEntry> _types = [];

    /// <summary>The type identifiers by assembly and full name.</summary>
    private readonly Dictionary<string, short> _typeIds = [];

    /// <summary>The attributes by identifier.</summary>
    private readonly Dictionary<short, AttributeEntry> _attributes = [];

    /// <summary>The attribute identifiers by owner and name.</summary>
    private readonly Dictionary<string, short> _attributeIds = [];

    /// <summary>The strings by identifier.</summary>
    private readonly Dictionary<short, string> _strings = [];

    /// <summary>The string identifiers by string.</summary>
    private readonly Dictionary<string, short> _stringIds = [];

    /// <summary>The next unused assembly identifier.</summary>
    private short _nextAssembly;

    /// <summary>The next unused type identifier.</summary>
    private short _nextType;

    /// <summary>The next unused attribute identifier.</summary>
    private short _nextAttribute;

    /// <summary>The next unused string identifier.</summary>
    private short _nextString;

    /// <summary>Gets the full name of the assembly that defines a known type.</summary>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <returns>The full name of the assembly, or an empty string when no loaded framework assembly defines the type.</returns>
    internal static string GetKnownAssemblyName(string typeFullName)
    {
        foreach (var assembly in s_knownAssemblies)
        {
            if (RegisteredTypeLookup.Find(assembly, typeFullName) is not null)
            {
                return assembly.FullName ?? string.Empty;
            }
        }

        return string.Empty;
    }

    /// <summary>Finds the identifier of a known type.</summary>
    /// <param name="typeName">The name of the type in the table of known types.</param>
    /// <param name="typeId">Receives the negative identifier.</param>
    /// <returns>Whether the table has the type.</returns>
    internal static bool TryGetKnownTypeId(string typeName, out short typeId) => s_knownTypeIds.Value.TryGetValue(typeName, out typeId);

    /// <summary>Gets the assemblies that hold the known types, which declare the namespaces of the framework.</summary>
    /// <returns>The assemblies.</returns>
    internal static Assembly[] GetKnownAssemblies() => s_knownAssemblies;

    /// <summary>Finds the identifier of a known property of a known type.</summary>
    /// <param name="ownerTypeId">The identifier of the type that declares the property.</param>
    /// <param name="name">The name of the property.</param>
    /// <param name="attributeId">Receives the negative identifier of the known property.</param>
    /// <returns>Whether the property is a known property of that exact type.</returns>
    internal static bool TryGetKnownAttributeId(short ownerTypeId, string name, out short attributeId) =>
        s_knownAttributeIds.Value.TryGetValue(AttributeKey(ownerTypeId, name), out attributeId);

    /// <summary>Records the definition that a map table record makes.</summary>
    /// <param name="record">The record.</param>
    internal void Load(BamlRecord record)
    {
        var type = record.Type;
        if (type == BamlRecordType.AssemblyInfo)
        {
            AddAssembly((short)record.Numbers[0], record.Strings[0]);
        }
        else if (type is BamlRecordType.TypeInfo or BamlRecordType.TypeSerializerInfo)
        {
            AddType((short)record.Numbers[0], (short)(record.Numbers[1] & AssemblyIdMask), record.Strings[0]);
        }
        else if (type == BamlRecordType.AttributeInfo)
        {
            AddAttribute((short)record.Numbers[0], (short)record.Numbers[1], (BamlAttributeUsage)record.Numbers[2], record.Strings[0]);
        }
        else if (type == BamlRecordType.StringInfo)
        {
            AddString((short)record.Numbers[0], record.Strings[0]);
        }
    }

    /// <summary>Gets the full name of the assembly that defines a type.</summary>
    /// <param name="typeId">The type identifier.</param>
    /// <returns>The full name of the assembly.</returns>
    internal string GetTypeAssemblyName(short typeId)
    {
        if (typeId < 0)
        {
            return GetKnownAssemblyName(GetTypeName(typeId));
        }

        var entry = GetType(typeId);
        return _assemblies.TryGetValue(entry.AssemblyId, out var name) ? name : string.Empty;
    }

    /// <summary>Gets the full name of a type.</summary>
    /// <param name="typeId">The type identifier; a negative identifier names a known type.</param>
    /// <returns>The full name.</returns>
    internal string GetTypeName(short typeId)
    {
        if (typeId < 0)
        {
            var index = -typeId;
            return index < BamlKnownTypes.GetCount() ? BamlKnownTypes.GetName(index) : throw Unknown("type", typeId);
        }

        return GetType(typeId).Name;
    }

    /// <summary>Gets the name of an assembly.</summary>
    /// <param name="assemblyId">The assembly identifier.</param>
    /// <returns>The full name of the assembly.</returns>
    internal string GetAssemblyName(short assemblyId) =>
        _assemblies.TryGetValue(assemblyId, out var name) ? name : throw Unknown("assembly", assemblyId);

    /// <summary>Gets the identifier of the type that owns an attribute.</summary>
    /// <param name="attributeId">The attribute identifier; a negative identifier names a known property.</param>
    /// <returns>The type identifier.</returns>
    internal short GetAttributeOwner(short attributeId)
    {
        if (attributeId >= 0)
        {
            return GetAttribute(attributeId).OwnerId;
        }

        var name = GetKnownAttributeName(attributeId);
        var owner = name[..name.IndexOf(PropertySeparator, StringComparison.Ordinal)];
        return s_knownTypeIds.Value.TryGetValue(FindKnownTypeBySimpleName(owner), out var id) ? id : throw Unknown("property owner", attributeId);
    }

    /// <summary>Gets the name of an attribute without its owner.</summary>
    /// <param name="attributeId">The attribute identifier.</param>
    /// <returns>The name.</returns>
    internal string GetAttributeName(short attributeId)
    {
        if (attributeId >= 0)
        {
            return GetAttribute(attributeId).Name;
        }

        var name = GetKnownAttributeName(attributeId);
        return name[(name.IndexOf(PropertySeparator, StringComparison.Ordinal) + 1)..];
    }

    /// <summary>Gets how an attribute is used.</summary>
    /// <param name="attributeId">The attribute identifier.</param>
    /// <returns>The usage; known properties have the default usage.</returns>
    internal BamlAttributeUsage GetAttributeUsage(short attributeId) =>
        attributeId >= 0 ? GetAttribute(attributeId).Usage : BamlAttributeUsage.Default;

    /// <summary>Gets a string of the string table.</summary>
    /// <param name="stringId">The string identifier; the negative identifiers name the known strings.</param>
    /// <returns>The string.</returns>
    internal string GetString(short stringId) => stringId switch
    {
        NameStringId => NameString,
        UidStringId => UidString,
        _ => _strings.TryGetValue(stringId, out var value) ? value : throw Unknown("string", stringId),
    };

    /// <summary>Finds a type, defining it with new map table records when the stream does not know it.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <param name="output">The records that receive the definitions, which must be written before the record that uses the type.</param>
    /// <returns>The type identifier.</returns>
    internal short EnsureType(string assemblyName, string typeFullName, List<BamlRecord> output) =>
        EnsureType(assemblyName, typeFullName, null, output);

    /// <summary>
    /// Finds a type, defining it with new map table records when the stream does not know it. A type that WPF writes a serializer for
    /// (a template, which <c>XamlTypeMapper.GetXamlSerializerForType</c> gives <c>XamlTemplateSerializer</c>) is defined with a
    /// <c>TypeSerializerInfo</c> record, and a type that is not public is flagged, as <c>BamlMapTable.AddTypeInfoMap</c> writes them.
    /// </summary>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <param name="elementType">The type, or null when it is not loaded or is a converter or serializer type, which has neither a serializer nor a flag.</param>
    /// <param name="output">The records that receive the definitions, which must be written before the record that uses the type.</param>
    /// <returns>The type identifier.</returns>
    internal short EnsureType(string assemblyName, string typeFullName, Type? elementType, List<BamlRecord> output)
    {
        if (TryGetTypeId(assemblyName, typeFullName, out var existing))
        {
            return existing;
        }

        if (string.IsNullOrEmpty(assemblyName))
        {
            throw new InvalidOperationException($"The assembly of the type '{typeFullName}' is not known, so the type cannot be written.");
        }

        // The serializer is written before the type, which refers to it.
        var serializerName = GetSerializerName(elementType);
        var serializerId = serializerName.Length == 0 ? (short)0 : EnsureType(string.Empty, serializerName, null, output);
        var assemblyId = EnsureAssembly(assemblyName, output);
        var id = _nextType;
        AddType(id, assemblyId, typeFullName);
        var assemblyAndFlags = IsInternalType(elementType) ? assemblyId | InternalTypeFlag : assemblyId;
        output.Add(serializerName.Length == 0
            ? BamlRecord.Create(BamlRecordType.TypeInfo, [id, assemblyAndFlags], typeFullName)
            : BamlRecord.Create(BamlRecordType.TypeSerializerInfo, [id, assemblyAndFlags, serializerId], typeFullName));
        return id;
    }

    /// <summary>Finds the identifier of a type that is known or that the stream defines.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <param name="typeId">Receives the identifier; a known type has a negative one.</param>
    /// <returns>Whether the type has an identifier.</returns>
    internal bool TryGetTypeId(string assemblyName, string typeFullName, out short typeId) =>
        s_knownTypeIds.Value.TryGetValue(typeFullName, out typeId) || _typeIds.TryGetValue(assemblyName + KeySeparator + typeFullName, out typeId);

    /// <summary>Finds an attribute, defining it with new map table records when the stream does not know it.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the attribute.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="output">The records that receive the definitions, which must be written before the record that uses the attribute.</param>
    /// <returns>The attribute identifier.</returns>
    internal short EnsureAttribute(string assemblyName, string ownerTypeFullName, string name, List<BamlRecord> output)
    {
        var ownerId = EnsureType(assemblyName, ownerTypeFullName, output);
        if (s_knownAttributeIds.Value.TryGetValue(AttributeKey(ownerId, name), out var known))
        {
            return known;
        }

        if (_attributeIds.TryGetValue(AttributeKey(ownerId, name), out var existing))
        {
            return existing;
        }

        var id = _nextAttribute;
        AddAttribute(id, ownerId, BamlAttributeUsage.Default, name);
        output.Add(BamlRecord.Create(BamlRecordType.AttributeInfo, [id, ownerId, (long)BamlAttributeUsage.Default], name));
        return id;
    }

    /// <summary>Finds a string, defining it with a new map table record when the stream does not know it.</summary>
    /// <param name="value">The string.</param>
    /// <param name="output">The records that receive the definition, which must be written before the record that uses the string.</param>
    /// <returns>The string identifier.</returns>
    internal short EnsureString(string value, List<BamlRecord> output)
    {
        if (string.Equals(value, NameString, StringComparison.Ordinal))
        {
            return NameStringId;
        }

        if (string.Equals(value, UidString, StringComparison.Ordinal))
        {
            return UidStringId;
        }

        if (_stringIds.TryGetValue(value, out var existing))
        {
            return existing;
        }

        var id = _nextString;
        AddString(id, value);
        output.Add(BamlRecord.Create(BamlRecordType.StringInfo, [id], value));
        return id;
    }

    /// <summary>Creates an independent copy of the table.</summary>
    /// <returns>The copy.</returns>
    internal BamlMapTable Clone()
    {
        BamlMapTable copy = new()
        {
            _nextAssembly = _nextAssembly,
            _nextType = _nextType,
            _nextAttribute = _nextAttribute,
            _nextString = _nextString,
        };
        foreach (var pair in _assemblies)
        {
            copy._assemblies.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _assemblyIds)
        {
            copy._assemblyIds.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _types)
        {
            copy._types.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _typeIds)
        {
            copy._typeIds.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _attributes)
        {
            copy._attributes.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _attributeIds)
        {
            copy._attributeIds.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _strings)
        {
            copy._strings.Add(pair.Key, pair.Value);
        }

        foreach (var pair in _stringIds)
        {
            copy._stringIds.Add(pair.Key, pair.Value);
        }

        return copy;
    }

    /// <summary>Finds the assemblies that hold the known types: the assemblies of the control hierarchy, the XAML library and the core library.</summary>
    /// <returns>The assemblies.</returns>
    private static Assembly[] CreateKnownAssemblies()
    {
        List<Assembly> assemblies = [];
        for (var type = typeof(Button); type is not null; type = type.BaseType)
        {
            if (!assemblies.Contains(type.Assembly))
            {
                assemblies.Add(type.Assembly);
            }
        }

        assemblies.Add(typeof(XamlType).Assembly);
        assemblies.Add(typeof(object).Assembly);
        assemblies.Add(typeof(Uri).Assembly);
        return [.. assemblies];
    }

    /// <summary>Creates the lookup of known types.</summary>
    /// <returns>The identifiers by full name.</returns>
    private static Dictionary<string, short> CreateKnownTypeIds()
    {
        Dictionary<string, short> ids = [];
        for (var index = 1; index < BamlKnownTypes.GetCount(); index++)
        {
            _ = ids.TryAdd(BamlKnownTypes.GetName(index), (short)-index);
        }

        return ids;
    }

    /// <summary>Creates the lookup of known properties.</summary>
    /// <returns>The identifiers by owner identifier and name.</returns>
    private static Dictionary<string, short> CreateKnownAttributeIds()
    {
        Dictionary<string, short> ids = [];
        for (var index = 1; index < BamlKnownProperties.GetCount(); index++)
        {
            var name = BamlKnownProperties.GetName(index);
            var separator = name.IndexOf(PropertySeparator, StringComparison.Ordinal);
            if (separator > 0 && s_knownTypeIds.Value.TryGetValue(FindKnownTypeBySimpleName(name[..separator]), out var owner))
            {
                _ = ids.TryAdd(AttributeKey(owner, name[(separator + 1)..]), (short)-index);
            }
        }

        return ids;
    }

    /// <summary>Finds the full name of the first known type with a simple name.</summary>
    /// <param name="simpleName">The name without namespace.</param>
    /// <returns>The full name, or an empty string.</returns>
    private static string FindKnownTypeBySimpleName(string simpleName)
    {
        for (var index = 1; index < BamlKnownTypes.GetCount(); index++)
        {
            var name = BamlKnownTypes.GetName(index);
            if (string.Equals(name[(name.LastIndexOf('.') + 1)..], simpleName, StringComparison.Ordinal))
            {
                return name;
            }
        }

        return string.Empty;
    }

    /// <summary>Gets the name of the serializer that WPF writes for a type: the style serializer for a style and the template serializer for a template.</summary>
    /// <param name="type">The type, or null.</param>
    /// <returns>The name in the table of known types, or an empty string when the type has no serializer.</returns>
    private static string GetSerializerName(Type? type)
    {
        if (type is null)
        {
            return string.Empty;
        }

        if (type == typeof(Style))
        {
            return StyleSerializerName;
        }

        return typeof(FrameworkTemplate).IsAssignableFrom(type) ? TemplateSerializerName : string.Empty;
    }

    /// <summary>Determines whether a type is not visible outside its assembly, as <c>ReflectionHelper.IsInternalType</c> does.</summary>
    /// <param name="type">The type, or null.</param>
    /// <returns>Whether the type is internal, which is false for a type that is not loaded.</returns>
    private static bool IsInternalType(Type? type)
    {
        if (type is null)
        {
            return false;
        }

        var current = type;

        // An internal nested type, or a public type nested in one, takes the visibility of its declaring types.
        while ((current.IsNestedAssembly || current.IsNestedFamORAssem || (type != current && current.IsNestedPublic)) && current.DeclaringType is { } declaring)
        {
            current = declaring;
        }

        return current.IsNotPublic || (type != current && current.IsPublic);
    }

    /// <summary>Gets the name of a known property.</summary>
    /// <param name="attributeId">The negative attribute identifier.</param>
    /// <returns>The owner and the property joined by an underscore.</returns>
    private static string GetKnownAttributeName(short attributeId)
    {
        var index = -attributeId;
        return index < BamlKnownProperties.GetCount() ? BamlKnownProperties.GetName(index) : throw Unknown("property", attributeId);
    }

    /// <summary>Creates the key that finds an attribute by owner and name.</summary>
    /// <param name="ownerId">The owner type identifier.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The key.</returns>
    private static string AttributeKey(short ownerId, string name) => ownerId.ToString(System.Globalization.CultureInfo.InvariantCulture) + KeySeparator + name;

    /// <summary>Creates the exception for an identifier that no record defines.</summary>
    /// <param name="kind">What the identifier names.</param>
    /// <param name="id">The identifier.</param>
    /// <returns>The exception.</returns>
    private static InvalidDataException Unknown(string kind, short id) => new($"The BAML {kind} identifier {id} is not defined.");

    /// <summary>Registers a string.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="value">The string.</param>
    private void AddString(short id, string value)
    {
        _strings[id] = value;
        _stringIds[value] = id;
        _nextString = (short)Math.Max(_nextString, id + 1);
    }

    /// <summary>Registers an assembly.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="name">The full name.</param>
    private void AddAssembly(short id, string name)
    {
        _assemblies[id] = name;
        _assemblyIds[name] = id;
        _nextAssembly = (short)Math.Max(_nextAssembly, id + 1);
    }

    /// <summary>Registers a type.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="assemblyId">The identifier of the assembly.</param>
    /// <param name="name">The full name.</param>
    private void AddType(short id, short assemblyId, string name)
    {
        _types[id] = new(assemblyId, name);
        _typeIds[(_assemblies.TryGetValue(assemblyId, out var assembly) ? assembly : string.Empty) + KeySeparator + name] = id;
        _nextType = (short)Math.Max(_nextType, id + 1);
    }

    /// <summary>Registers an attribute.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="ownerId">The identifier of the owner type.</param>
    /// <param name="usage">The usage.</param>
    /// <param name="name">The name.</param>
    private void AddAttribute(short id, short ownerId, BamlAttributeUsage usage, string name)
    {
        _attributes[id] = new(ownerId, name, usage);
        _attributeIds[AttributeKey(ownerId, name)] = id;
        _nextAttribute = (short)Math.Max(_nextAttribute, id + 1);
    }

    /// <summary>Finds an assembly, defining it when the stream does not know it.</summary>
    /// <param name="assemblyName">The full name of the assembly.</param>
    /// <param name="output">The records that receive the definition.</param>
    /// <returns>The assembly identifier.</returns>
    private short EnsureAssembly(string assemblyName, List<BamlRecord> output)
    {
        if (_assemblyIds.TryGetValue(assemblyName, out var existing))
        {
            return existing;
        }

        var id = _nextAssembly;
        AddAssembly(id, assemblyName);
        output.Add(BamlRecord.Create(BamlRecordType.AssemblyInfo, [id], assemblyName));
        return id;
    }

    /// <summary>Gets a type entry.</summary>
    /// <param name="typeId">The non-negative type identifier.</param>
    /// <returns>The entry.</returns>
    private TypeEntry GetType(short typeId) => _types.TryGetValue(typeId, out var entry) ? entry : throw Unknown("type", typeId);

    /// <summary>Gets an attribute entry.</summary>
    /// <param name="attributeId">The non-negative attribute identifier.</param>
    /// <returns>The entry.</returns>
    private AttributeEntry GetAttribute(short attributeId) =>
        _attributes.TryGetValue(attributeId, out var entry) ? entry : throw Unknown("attribute", attributeId);

    /// <summary>A type that a map table defines.</summary>
    /// <param name="AssemblyId">The identifier of the defining assembly.</param>
    /// <param name="Name">The full name of the type.</param>
    private readonly record struct TypeEntry(short AssemblyId, string Name);

    /// <summary>An attribute that a map table defines.</summary>
    /// <param name="OwnerId">The identifier of the owner type.</param>
    /// <param name="Name">The name of the attribute.</param>
    /// <param name="Usage">How the attribute is used.</param>
    private readonly record struct AttributeEntry(short OwnerId, string Name, BamlAttributeUsage Usage);
}
