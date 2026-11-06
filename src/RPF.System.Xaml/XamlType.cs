// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Text;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace System.Xaml;

/// <summary>Describes a type in a XAML schema.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2301", Justification = "The canonical XAML descriptor is extensible and implements IEquatable<XamlType>.")]
public partial class XamlType : IEquatable<XamlType>
{
    /// <summary>Stores the cache.</summary>
    private readonly ConcurrentDictionary<string, object> _cache = new(StringComparer.Ordinal);

    /// <summary>Stores the name.</summary>
    private readonly string _name;

    /// <summary>Retains the context that owns this descriptor's metadata.</summary>
    private readonly XamlSchemaContext _schemaContext;

    /// <summary>Stores the type arguments.</summary>
    private readonly IList<XamlType> _typeArguments;

    /// <summary>Stores the explicit unknown.</summary>
    private readonly bool _explicitUnknown;

    /// <summary>Stores the members.</summary>
    private ConcurrentDictionary<string, CacheValue<XamlMember>> _members;

    /// <summary>Stores the attachable members.</summary>
    private ConcurrentDictionary<string, CacheValue<XamlMember>> _attachableMembers;

    /// <summary>Stores the namespaces.</summary>
    private IList<string> _namespaces;

    /// <summary>Stores the members complete.</summary>
    private volatile bool _membersComplete;

    /// <summary>Stores the attachable complete.</summary>
    private volatile bool _attachableComplete;

    /// <summary>Stores the all members.</summary>
    private ICollection<XamlMember> _allMembers;

    /// <summary>Stores the all attachable members.</summary>
    private ICollection<XamlMember> _allAttachableMembers;

    /// <summary>Initializes a new instance of the <see cref = "XamlType"/> class.</summary>
    /// <param name = "unknownTypeNamespace">The namespace.</param>
    /// <param name = "unknownTypeName">The type name.</param>
    /// <param name = "typeArguments">The generic arguments.</param>
    /// <param name = "schemaContext">The owning schema context.</param>
    public XamlType(string unknownTypeNamespace, string unknownTypeName, IList<XamlType> typeArguments, XamlSchemaContext schemaContext)
    {
        ArgumentNullException.ThrowIfNull(unknownTypeNamespace);
        _name = unknownTypeName ?? throw new ArgumentNullException(nameof(unknownTypeName));
        _schemaContext = schemaContext ?? throw new ArgumentNullException(nameof(schemaContext));
        _typeArguments = CopyArguments(typeArguments);
        _namespaces = Array.AsReadOnly(new[] { unknownTypeNamespace });
        _explicitUnknown = true;
    }

    /// <summary>Initializes a new instance of the <see cref = "XamlType"/> class.</summary>
    /// <param name = "underlyingType">The CLR type.</param>
    /// <param name = "schemaContext">The owning schema context.</param>
    public XamlType(Type underlyingType, XamlSchemaContext schemaContext)
        : this(underlyingType, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "XamlType"/> class.</summary>
    /// <param name = "underlyingType">The CLR type.</param>
    /// <param name = "schemaContext">The owning schema context.</param>
    /// <param name = "invoker">The invocation implementation.</param>
    public XamlType(Type underlyingType, XamlSchemaContext schemaContext, XamlTypeInvoker invoker)
        : this(null, underlyingType, schemaContext, invoker)
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "XamlType"/> class.</summary>
    /// <param name = "alias">The alias.</param>
    /// <param name = "underlyingType">The underlying type.</param>
    /// <param name = "schemaContext">The schema context.</param>
    /// <param name = "invoker">The invoker.</param>
    internal XamlType(string alias, Type underlyingType, XamlSchemaContext schemaContext, XamlTypeInvoker invoker)
    {
        ArgumentNullException.ThrowIfNull(underlyingType);
        _name = alias ?? GetTypeName(underlyingType);
        _schemaContext = schemaContext ?? throw new ArgumentNullException(nameof(schemaContext));
        var generic = underlyingType;
        while (generic.IsArray)
        {
            generic = generic.GetElementType();
        }

        if (generic.IsGenericType)
        {
            _typeArguments = MapTypes(generic.GetGenericArguments());
        }

        _cache[nameof(UnderlyingType)] = new CacheValue<Type>(underlyingType);
        _cache[nameof(IsUnknown)] = new CacheValue<bool>(false);
        if (invoker is null)
        {
            return;
        }

        _cache[nameof(Invoker)] = new CacheValue<XamlTypeInvoker>(invoker);
    }

    /// <summary>Initializes a new instance of the <see cref = "XamlType"/> class.</summary>
    /// <param name = "typeName">The type name.</param>
    /// <param name = "typeArguments">The generic arguments.</param>
    /// <param name = "schemaContext">The owning schema context.</param>
    protected XamlType(string typeName, IList<XamlType> typeArguments, XamlSchemaContext schemaContext)
    {
        _name = typeName ?? throw new ArgumentNullException(nameof(typeName));
        _schemaContext = schemaContext ?? throw new ArgumentNullException(nameof(schemaContext));
        _typeArguments = CopyArguments(typeArguments);
    }

    /// <summary>Gets the schema context.</summary>
    public XamlSchemaContext SchemaContext => _schemaContext;

    /// <summary>Gets the type name.</summary>
    public string Name => _name;

    /// <summary>Gets the generic arguments, or null.</summary>
    public IList<XamlType> TypeArguments => _typeArguments;

    /// <summary>Gets the underlying CLR type.</summary>
    public Type UnderlyingType
    {
        [return: System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.All)]
        get => Cached(nameof(UnderlyingType), LookupUnderlyingType);
    }

    /// <summary>Gets whether the type is unresolved.</summary>
    public bool IsUnknown => _explicitUnknown || Cached(nameof(IsUnknown), () =>
    {
        var unknown = LookupIsUnknown();
        if (!unknown)
        {
            _ = UnderlyingType;
        }

        return unknown;
    });

    /// <summary>Gets the base schema type.</summary>
    public XamlType BaseType => Cached(nameof(BaseType), () => IsUnknown ? XamlLanguage.Object : LookupBaseType());

    /// <summary>Gets the invocation implementation.</summary>
    public XamlTypeInvoker Invoker => Cached(nameof(Invoker), () => IsUnknown ? XamlTypeInvoker.UnknownInvoker : LookupInvoker() ?? XamlTypeInvoker.UnknownInvoker);

    /// <summary>Gets whether the name follows XAML naming rules.</summary>
    public bool IsNameValid => Cached(nameof(IsNameValid), () => ValidName(Name));

    /// <summary>Gets the preferred namespace.</summary>
    public string PreferredXamlNamespace => FirstNamespace(GetXamlNamespaces());

    /// <summary>Gets whether generic arguments are present.</summary>
    public bool IsGeneric => TypeArguments is not null;

    /// <summary>Gets whether construction requires arguments.</summary>
    public bool ConstructionRequiresArguments => Flag(nameof(ConstructionRequiresArguments), LookupConstructionRequiresArguments);

    /// <summary>Gets whether the type is ambient.</summary>
    public bool IsAmbient => Flag(nameof(IsAmbient), LookupIsAmbient);

    /// <summary>Gets whether the type is an array.</summary>
    public bool IsArray => CollectionKind == XamlCollectionKind.Array;

    /// <summary>Gets whether the type is a collection.</summary>
    public bool IsCollection => CollectionKind == XamlCollectionKind.Collection;

    /// <summary>Gets whether the type can be constructed.</summary>
    public bool IsConstructible => Flag(nameof(IsConstructible), LookupIsConstructible, true);

    /// <summary>Gets whether the type is a dictionary.</summary>
    public bool IsDictionary => CollectionKind == XamlCollectionKind.Dictionary;

    /// <summary>Gets whether the type is a markup extension.</summary>
    public bool IsMarkupExtension => Flag(nameof(IsMarkupExtension), LookupIsMarkupExtension);

    /// <summary>Gets whether the type implements a name scope.</summary>
    public bool IsNameScope => Flag(nameof(IsNameScope), LookupIsNameScope);

    /// <summary>Gets whether the type permits null.</summary>
    public bool IsNullable => Flag(nameof(IsNullable), LookupIsNullable, true);

    /// <summary>Gets whether the type is publicly visible.</summary>
    public bool IsPublic => Flag(nameof(IsPublic), LookupIsPublic, true);

    /// <summary>Gets whether the type can be used during initialization.</summary>
    public bool IsUsableDuringInitialization => Flag(nameof(IsUsableDuringInitialization), () =>
    {
        var result = LookupUsableDuringInitialization();
        if (result && IsMarkupExtension)
        {
            throw new XamlSchemaException("A markup extension cannot be usable during initialization.");
        }

        return result;
    });

    /// <summary>Gets whether whitespace is significant in this collection.</summary>
    public bool IsWhitespaceSignificantCollection => Flag(nameof(IsWhitespaceSignificantCollection), LookupIsWhitespaceSignificantCollection, true);

    /// <summary>Gets whether the type supports XML data.</summary>
    public bool IsXData => Flag(nameof(IsXData), LookupIsXData);

    /// <summary>Gets whether surrounding whitespace is trimmed.</summary>
    public bool TrimSurroundingWhitespace => Flag(nameof(TrimSurroundingWhitespace), LookupTrimSurroundingWhitespace);

    /// <summary>Gets the dictionary key type.</summary>
    public XamlType KeyType => !IsDictionary ? null : Cached(nameof(KeyType), () => LookupKeyType() ?? XamlLanguage.Object);

    /// <summary>Gets the collection item type.</summary>
    public XamlType ItemType => CollectionKind == XamlCollectionKind.None ? null : Cached(nameof(ItemType), () => LookupItemType() ?? XamlLanguage.Object);

    /// <summary>Gets the content types allowed by this collection.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "The canonical property distinguishes unavailable content metadata with null.")]
    public IList<XamlType> AllowedContentTypes => !(IsCollection || IsDictionary) ? null : Cached(nameof(AllowedContentTypes), () =>
         LookupAllowedContentTypes() ?? Array.AsReadOnly(Array.Empty<XamlType>()));

    /// <summary>Gets collection content wrapper types.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "The canonical property distinguishes unavailable content metadata with null.")]
    public IList<XamlType> ContentWrappers => !IsCollection ? null : Cached(nameof(ContentWrappers), () => LookupContentWrappers() ?? Array.AsReadOnly(Array.Empty<XamlType>()));

    /// <summary>Gets the content property.</summary>
    public XamlMember ContentProperty => Cached(nameof(ContentProperty), () => IsUnknown ? null : LookupContentProperty());

    /// <summary>Gets the type converter.</summary>
    public XamlValueConverter<TypeConverter> TypeConverter => Cached(nameof(TypeConverter), () => IsUnknown ? null : LookupTypeConverter());

    /// <summary>Gets the value serializer.</summary>
    public XamlValueConverter<ValueSerializer> ValueSerializer => Cached(nameof(ValueSerializer), () => IsUnknown ? null : LookupValueSerializer());

    /// <summary>Gets the deferred content loader.</summary>
    public XamlValueConverter<XamlDeferringLoader> DeferringLoader => Cached(nameof(DeferringLoader), () => IsUnknown ? null : LookupDeferringLoader());

    /// <summary>Gets the markup extension return type.</summary>
    public XamlType MarkupExtensionReturnType => !IsMarkupExtension ? null : Cached(nameof(MarkupExtensionReturnType), () => LookupMarkupExtensionReturnType() ?? XamlLanguage.Object);

    /// <summary>Gets the add method.</summary>
    internal MethodInfo AddMethod => Cached(nameof(AddMethod), () => XamlTypeCollectionReflector.GetAddMethod(UnderlyingType, CollectionKind));

    /// <summary>Gets the enumerator method.</summary>
    internal MethodInfo EnumeratorMethod => Cached(nameof(EnumeratorMethod), () => CollectionKind == XamlCollectionKind.None
        ? null
        : XamlTypeCollectionReflector.GetEnumeratorMethod(UnderlyingType));

    /// <summary>Gets the set markup extension handler.</summary>
    internal EventHandler<XamlSetMarkupExtensionEventArgs> SetMarkupExtensionHandler => Cached(nameof(SetMarkupExtensionHandler), LookupSetMarkupExtensionHandler);

    /// <summary>Gets the set type converter handler.</summary>
    internal EventHandler<XamlSetTypeConverterEventArgs> SetTypeConverterHandler => Cached(nameof(SetTypeConverterHandler), LookupSetTypeConverterHandler);

    /// <summary>Gets the is usable as read only.</summary>
    internal bool IsUsableAsReadOnly => IsCollection || IsDictionary || IsXData;

    /// <summary>Gets the cached CLR type without asserting preserved member metadata.</summary>
    internal Type UnderlyingTypeForIdentity => Cached(nameof(UnderlyingType), LookupUnderlyingType);

    /// <summary>Gets the collection kind.</summary>
    private XamlCollectionKind CollectionKind => Cached(nameof(CollectionKind), () => IsUnknown ? XamlCollectionKind.None : LookupCollectionKind());

    /// <summary>Gets the lazily initialized ordinary member table.</summary>
    private ConcurrentDictionary<string, CacheValue<XamlMember>> Members => _members ??= new(StringComparer.Ordinal);

    /// <summary>Gets the lazily initialized attachable member table.</summary>
    private ConcurrentDictionary<string, CacheValue<XamlMember>> AttachableMembers => _attachableMembers ??= new(StringComparer.Ordinal);

    /// <summary>Gets the CLR type already published without triggering virtual lookup.</summary>
    private Type UnderlyingTypeIfSet => _cache.TryGetValue(nameof(UnderlyingType), out var value) ? ((CacheValue<Type>)value).Value : null;

    /// <summary>Compares two schema types.</summary>
    /// <param name = "xamlType1">The first type.</param>
    /// <param name = "xamlType2">The second type.</param>
    /// <returns>Whether the types are equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2464", Justification = "Canonical XAML type value equality excludes mutable lazy caches.")]
    public static bool operator ==(XamlType xamlType1, XamlType xamlType2)
    {
        if (ReferenceEquals(xamlType1, xamlType2))
        {
            return true;
        }

        if (xamlType1 is null || xamlType2 is null)
        {
            return false;
        }

        if (xamlType1.IsUnknown != xamlType2.IsUnknown)
        {
            return false;
        }

        return !xamlType1.IsUnknown ? xamlType1.UnderlyingType == xamlType2.UnderlyingType : xamlType1.Name == xamlType2.Name &&
             FirstNamespace(xamlType1._namespaces) == FirstNamespace(xamlType2._namespaces) && EqualArguments(xamlType1.TypeArguments, xamlType2.TypeArguments);
    }

    /// <summary>Compares two schema types for inequality.</summary>
    /// <param name = "xamlType1">The first type.</param>
    /// <param name = "xamlType2">The second type.</param>
    /// <returns>Whether the types differ.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1172", Justification = "Canonical inequality complements equality without recursively invoking itself.")]
    public static bool operator !=(XamlType xamlType1, XamlType xamlType2) => !(xamlType1 == xamlType2);

    /// <summary>Finds a nonattachable member.</summary>
    /// <param name = "name">The member name.</param>
    /// <returns>The member, or null.</returns>
    public XamlMember GetMember(string name) => Member(Members, name, _membersComplete, () => LookupMember(name, false));

    /// <summary>Finds an attachable member.</summary>
    /// <param name = "name">The member name.</param>
    /// <returns>The member, or null.</returns>
    public XamlMember GetAttachableMember(string name) => Member(AttachableMembers, name, _attachableComplete, () => LookupAttachableMember(name));

    /// <summary>Gets all nonattachable members.</summary>
    /// <returns>The member collection.</returns>
    public ICollection<XamlMember> GetAllMembers()
    {
        if (_membersComplete)
        {
            return _allMembers;
        }

        var members = Members;
        var result = IsUnknown ? Array.Empty<XamlMember>() : LookupAllMembers();
        if (result is not null)
        {
            foreach (var member in result)
            {
                _ = members.TryAdd(member.Name, new(member));
            }

            _allMembers = SnapshotMembers(members);
            _membersComplete = true;
        }

        return _allMembers ?? SnapshotMembers(members);
    }

    /// <summary>Gets all attachable members.</summary>
    /// <returns>The member collection.</returns>
    public ICollection<XamlMember> GetAllAttachableMembers()
    {
        if (_attachableComplete)
        {
            return _allAttachableMembers;
        }

        var members = AttachableMembers;
        var result = IsUnknown ? null : LookupAllAttachableMembers();
        if (result is not null)
        {
            foreach (var member in result)
            {
                _ = members.TryAdd(member.Name, new(member));
            }
        }

        _allAttachableMembers = SnapshotMembers(members);
        _attachableComplete = true;
        return _allAttachableMembers;
    }

    /// <summary>Finds the property aliased by a directive.</summary>
    /// <param name = "directive">The directive.</param>
    /// <returns>The aliased property, or null.</returns>
    public XamlMember GetAliasedProperty(XamlDirective directive)
    {
        ArgumentNullException.ThrowIfNull(directive, "key");
        var key = AliasKey(directive);
        if (key is null)
        {
            return IsUnknown ? null : LookupAliasedProperty(directive);
        }

        return Cached($"Alias.{key}", () => IsUnknown ? null : LookupAliasedProperty(directive));
    }

    /// <summary>Gets positional constructor parameter types.</summary>
    /// <param name = "parameterCount">The argument count.</param>
    /// <returns>The parameter types, or null.</returns>
    public IList<XamlType> GetPositionalParameters(int parameterCount) =>
        Cached($"Positional.{parameterCount.ToString(System.Globalization.CultureInfo.InvariantCulture)}", () => IsUnknown ? null : LookupPositionalParameters(parameterCount));

    /// <summary>Gets the namespaces that identify this type.</summary>
    /// <returns>The namespace list.</returns>
    public virtual IList<string> GetXamlNamespaces() => _namespaces ??= UnderlyingType is null
        ? Array.AsReadOnly(new[] { string.Empty })
        : SchemaContext.GetXamlNamespaces(UnderlyingType) ?? Array.AsReadOnly(new[] { string.Empty });

    /// <summary>Determines whether values can be assigned to another type.</summary>
    /// <param name = "xamlType">The destination type.</param>
    /// <returns>Whether assignment is supported.</returns>
    public virtual bool CanAssignTo(XamlType xamlType)
    {
        if (xamlType is null)
        {
            return false;
        }

        for (var current = this; current is not null; current = current.BaseType)
        {
            if (current.UnderlyingType is not null && xamlType.UnderlyingType is not null)
            {
                return xamlType.UnderlyingType.IsAssignableFrom(current.UnderlyingType);
            }

            if (current == xamlType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Formats the type name.</summary>
    /// <returns>The formatted name.</returns>
    public override string ToString()
    {
        var builder = new StringBuilder();
        if (_namespaces?.Count > 0 && !string.IsNullOrEmpty(_namespaces[0]))
        {
            _ = builder.Append('{').Append(PreferredXamlNamespace).Append('}');
        }
        else if (UnderlyingTypeIfSet is { } underlyingType)
        {
            _ = builder.Append(underlyingType.Namespace).Append('.');
        }

        _ = builder.Append(Name);
        if (IsGeneric)
        {
            _ = builder.Append('(').Append(string.Join(", ", TypeArguments)).Append(')');
        }

        return builder.ToString();
    }

    /// <summary>Compares schema types.</summary>
    /// <param name = "obj">The object to compare.</param>
    /// <returns>Whether the types are equal.</returns>
    public override bool Equals(object obj) => this == obj as XamlType;

    /// <summary>Compares schema types.</summary>
    /// <param name = "other">The type to compare.</param>
    /// <returns>Whether the types are equal.</returns>
    public bool Equals(XamlType other) => this == other;

    /// <summary>Gets the schema type hash code.</summary>
    /// <returns>The hash code.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2481", Justification = "Canonical custom known types without CLR identities retain the object identity hash.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST1482", Justification = "Canonical unknown type hashes include namespaces and preserve lazy namespace discovery behavior.")]
    public override int GetHashCode()
    {
        if (!IsUnknown)
        {
            return UnderlyingType is null ? base.GetHashCode() : UnderlyingType.GetHashCode() ^ 8;
        }

        var result = Name.GetHashCode();
        if (_namespaces?.Count > 0)
        {
            result ^= _namespaces[0].GetHashCode();
        }

        if (TypeArguments is not null)
        {
            foreach (var argument in TypeArguments)
            {
                result ^= argument.GetHashCode();
            }
        }

        return result;
    }

    /// <summary>Resolves the copy arguments.</summary>
    /// <param name = "arguments">The arguments.</param>
    /// <returns>The resolved metadata value.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "Null distinguishes a nongeneric descriptor from descriptors with type arguments.")]
    private static ReadOnlyCollection<XamlType> CopyArguments(IList<XamlType> arguments)
    {
        if (arguments is null || arguments.Count == 0)
        {
            return null;
        }

        var copy = new XamlType[arguments.Count];
        for (var index = 0; index < copy.Length; index++)
        {
            copy[index] = arguments[index] ?? throw new ArgumentException("The type arguments cannot contain null.");
        }

        return Array.AsReadOnly(copy);
    }

    /// <summary>Resolves the valid name.</summary>
    /// <param name = "name">The name.</param>
    /// <returns>The resolved metadata value.</returns>
    private static bool ValidName(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return false;
        }

        try
        {
            _ = System.Xml.XmlConvert.VerifyNCName(name);
            return !name.Contains('.') && !name.Contains('-');
        }
        catch (System.Xml.XmlException)
        {
            return false;
        }
    }

    /// <summary>Resolves the get type name.</summary>
    /// <param name = "type">The type.</param>
    /// <returns>The resolved metadata value.</returns>
    private static string GetTypeName(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`');
        if (tick >= 0)
        {
            var array = name.IndexOf('[', tick);
            name = name[..tick] + (array < 0 ? string.Empty : name[array..]);
        }

        return type.IsNested ? $"{GetTypeName(type.DeclaringType)}+{name}" : name;
    }

    /// <summary>Resolves the first namespace.</summary>
    /// <param name = "namespaces">The namespaces.</param>
    /// <returns>The resolved metadata value.</returns>
    private static string FirstNamespace(IList<string> namespaces) => namespaces is { Count: > 0 } ? namespaces[0] : null;

    /// <summary>Resolves the alias key.</summary>
    /// <param name = "directive">The directive.</param>
    /// <returns>The resolved metadata value.</returns>
    private static string AliasKey(XamlDirective directive)
    {
        if (directive == XamlLanguage.Name)
        {
            return "Name";
        }

        if (directive == XamlLanguage.Key)
        {
            return "Key";
        }

        if (directive == XamlLanguage.Uid)
        {
            return "Uid";
        }

        return directive == XamlLanguage.Lang ? "Lang" : null;
    }

    /// <summary>Resolves the equal arguments.</summary>
    /// <param name = "first">The first.</param>
    /// <param name = "second">The second.</param>
    /// <returns>The resolved metadata value.</returns>
    private static bool EqualArguments(IList<XamlType> first, IList<XamlType> second)
    {
        var count = first?.Count ?? 0;
        if (count != (second?.Count ?? 0))
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            if (first[index] != second[index])
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Resolves the snapshot members.</summary>
    /// <param name = "members">The members.</param>
    /// <returns>The resolved metadata value.</returns>
    private static ReadOnlyCollection<XamlMember> SnapshotMembers(ConcurrentDictionary<string, CacheValue<XamlMember>> members)
    {
        var result = new List<XamlMember>();
        foreach (var item in members)
        {
            if (item.Value.Value is not null)
            {
                result.Add(item.Value.Value);
            }
        }

        return result.AsReadOnly();
    }

    /// <summary>Resolves the cached.</summary>
    /// <typeparam name = "T">The metadata value type.</typeparam>
    /// <param name = "key">The key.</param>
    /// <param name = "lookup">The lookup.</param>
    /// <returns>The resolved metadata value.</returns>
    private T Cached<T>(string key, Func<T> lookup)
    {
        if (_cache.TryGetValue(key, out var cached))
        {
            return ((CacheValue<T>)cached).Value;
        }

        var value = new CacheValue<T>(lookup());
        return ((CacheValue<T>)_cache.GetOrAdd(key, value)).Value;
    }

    /// <summary>Resolves the flag.</summary>
    /// <param name = "key">The key.</param>
    /// <param name = "lookup">The lookup.</param>
    /// <param name = "unknownDefault">The unknown default.</param>
    /// <returns>The resolved metadata value.</returns>
    private bool Flag(string key, Func<bool> lookup, bool unknownDefault = false) => Cached(key, () => IsUnknown ? unknownDefault : lookup());

    /// <summary>Resolves the member.</summary>
    /// <param name = "members">The members.</param>
    /// <param name = "name">The name.</param>
    /// <param name = "complete">The complete.</param>
    /// <param name = "lookup">The lookup.</param>
    /// <returns>The resolved metadata value.</returns>
    private XamlMember Member(ConcurrentDictionary<string, CacheValue<XamlMember>> members, string name, bool complete, Func<XamlMember> lookup)
    {
        if (members.TryGetValue(name, out var value))
        {
            return value.Value;
        }

        return complete || IsUnknown ? null : members.GetOrAdd(name, new CacheValue<XamlMember>(lookup())).Value;
    }

    /// <summary>Resolves the map types.</summary>
    /// <param name = "types">The types.</param>
    /// <returns>The resolved metadata value.</returns>
    private ReadOnlyCollection<XamlType> MapTypes(Type[] types)
    {
        var result = new XamlType[types.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = SchemaContext.GetXamlType(types[index]);
        }

        return Array.AsReadOnly(result);
    }

    /// <summary>Provides cache value metadata.</summary>
    /// <typeparam name = "T">The metadata value type.</typeparam>
    /// <param name = "value">The value.</param>
    private sealed class CacheValue<T>(T value)
    {
        /// <summary>Gets the value.</summary>
        internal T Value { get; } = value;
    }
}
