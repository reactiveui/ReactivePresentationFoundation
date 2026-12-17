// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace System.Xaml;

/// <summary>Provides xaml type metadata.</summary>
public partial class XamlType
{
    /// <summary>Stores the dictionary arity.</summary>
    private const int DictionaryArity = 2;

    /// <summary>Stores the built in converters.</summary>
    private static readonly Dictionary<Type, Type> BuiltInConverters = new()
    {
        [typeof(string)] = typeof(StringConverter),
        [typeof(bool)] = typeof(BooleanConverter),
        [typeof(byte)] = typeof(ByteConverter),
        [typeof(sbyte)] = typeof(SByteConverter),
        [typeof(short)] = typeof(Int16Converter),
        [typeof(ushort)] = typeof(UInt16Converter),
        [typeof(int)] = typeof(Int32Converter),
        [typeof(uint)] = typeof(UInt32Converter),
        [typeof(long)] = typeof(Int64Converter),
        [typeof(ulong)] = typeof(UInt64Converter),
        [typeof(float)] = typeof(SingleConverter),
        [typeof(double)] = typeof(DoubleConverter),
        [typeof(decimal)] = typeof(DecimalConverter),
        [typeof(char)] = typeof(CharConverter),
        [typeof(DateTime)] = typeof(Replacements.DateTimeConverter2),
        [typeof(DateTimeOffset)] = typeof(Replacements.DateTimeOffsetConverter2),
        [typeof(TimeSpan)] = typeof(TimeSpanConverter),
        [typeof(Guid)] = typeof(GuidConverter)
    };

    /// <summary>Gets the attribute provider.</summary>
    private ICustomAttributeProvider AttributeProvider => Cached(nameof(AttributeProvider), LookupCustomAttributeProvider);

    /// <summary>Looks up the underlying CLR type.</summary>
    /// <returns>The CLR type, or null.</returns>
    protected virtual Type LookupUnderlyingType() => UnderlyingTypeIfSet;

    /// <summary>Looks up whether the type is unresolved.</summary>
    /// <returns>Whether the type is unresolved.</returns>
    protected virtual bool LookupIsUnknown() => _cache.TryGetValue(nameof(IsUnknown), out var value) ? ((CacheValue<bool>)value).Value : UnderlyingType is null;

    /// <summary>Looks up the base type.</summary>
    /// <returns>The base type, or null.</returns>
    protected virtual XamlType LookupBaseType()
    {
        if (UnderlyingType is null)
        {
            return XamlLanguage.Object;
        }

        var basis = UnderlyingType.BaseType;
        return basis is null ? null : SchemaContext.GetXamlType(basis);
    }

    /// <summary>Looks up an attribute provider supplied by a derived descriptor.</summary>
    /// <returns>The provider, or null.</returns>
    protected virtual ICustomAttributeProvider LookupCustomAttributeProvider() => null;

    /// <summary>Looks up the collection classification.</summary>
    /// <returns>The collection kind.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2201", Justification = "Canonical protected lookup throws before public lookup initializes method-based collection metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2409", Justification = "Canonical protected lookup throws before public lookup initializes method-based collection metadata.")]
    protected virtual XamlCollectionKind LookupCollectionKind()
    {
        var type = UnderlyingType;
        if (type is null)
        {
            return BaseType?.CollectionKind ?? XamlCollectionKind.None;
        }

        var kind = XamlTypeCollectionReflector.GetKind(type);
        if (!_cache.ContainsKey(nameof(IsUnknown)) && _namespaces is null &&
            ((kind == XamlCollectionKind.Collection && !typeof(System.Collections.IList).IsAssignableFrom(type)) ||
             (kind == XamlCollectionKind.Dictionary && !typeof(System.Collections.IDictionary).IsAssignableFrom(type))))
        {
            // Protected method-based classification requires the metadata state prepared by public lookup.
            throw new NullReferenceException();
        }

        return kind;
    }

    /// <summary>Looks up whether constructor arguments are required.</summary>
    /// <returns>Whether constructor arguments are required.</returns>
    protected virtual bool LookupConstructionRequiresArguments()
    {
        if (UnderlyingType?.IsValueType != false)
        {
            return false;
        }

        foreach (var constructor in Constructors())
        {
            if (constructor.GetParameters().Length == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Looks up whether the type can be constructed.</summary>
    /// <returns>Whether the type can be constructed.</returns>
    protected virtual bool LookupIsConstructible()
    {
        var type = UnderlyingType;
        if (type is null)
        {
            return true;
        }

        if (type.IsAbstract || type.IsInterface || type.IsNested || type.IsGenericParameter || type.IsGenericTypeDefinition)
        {
            return false;
        }

        if (type.IsValueType || !ConstructionRequiresArguments)
        {
            return true;
        }

        return HasConstructors();
    }

    /// <summary>Looks up the invoker.</summary>
    /// <returns>The invoker, or null.</returns>
    protected virtual XamlTypeInvoker LookupInvoker() => UnderlyingType is null ? null : new XamlTypeInvoker(this);

    /// <summary>Looks up whether the type is a markup extension.</summary>
    /// <returns>Whether the type is a markup extension.</returns>
    protected virtual bool LookupIsMarkupExtension() => UnderlyingType is null ? BaseType?.IsMarkupExtension ?? false : typeof(MarkupExtension).IsAssignableFrom(UnderlyingType);

    /// <summary>Looks up whether the type implements a name scope.</summary>
    /// <returns>Whether the type implements a name scope.</returns>
    protected virtual bool LookupIsNameScope() => UnderlyingType is null ? BaseType?.IsNameScope ?? false : typeof(INameScope).IsAssignableFrom(UnderlyingType);

    /// <summary>Looks up whether the type supports XML data.</summary>
    /// <returns>Whether the type supports XML data.</returns>
    protected virtual bool LookupIsXData() => UnderlyingType is null ? BaseType?.IsXData ?? false : typeof(System.Xml.Serialization.IXmlSerializable).IsAssignableFrom(UnderlyingType);

    /// <summary>Looks up whether the type permits null.</summary>
    /// <returns>Whether the type permits null.</returns>
    protected virtual bool LookupIsNullable() => UnderlyingType?.IsValueType != true || Nullable.GetUnderlyingType(UnderlyingType)is not null;

    /// <summary>Looks up public visibility.</summary>
    /// <returns>Whether the type is public.</returns>
    protected virtual bool LookupIsPublic() => UnderlyingType?.IsVisible ?? true;

    /// <summary>Looks up whether the type is ambient.</summary>
    /// <returns>Whether the type is ambient.</returns>
    protected virtual bool LookupIsAmbient() => Attribute<AmbientAttribute>()is not null || (BaseType?.IsAmbient ?? false);

    /// <summary>Looks up significant collection whitespace.</summary>
    /// <returns>Whether collection whitespace is significant.</returns>
    protected virtual bool LookupIsWhitespaceSignificantCollection() => Attribute<WhitespaceSignificantCollectionAttribute>()is not null || (BaseType?
        .IsWhitespaceSignificantCollection ?? false);

    /// <summary>Looks up surrounding whitespace trimming.</summary>
    /// <returns>Whether surrounding whitespace is trimmed.</returns>
    protected virtual bool LookupTrimSurroundingWhitespace() => Attribute<TrimSurroundingWhitespaceAttribute>()is not null || (BaseType?.TrimSurroundingWhitespace ?? false);

    /// <summary>Looks up initialization usability.</summary>
    /// <returns>Whether the type is usable during initialization.</returns>
    protected virtual bool LookupUsableDuringInitialization() => Attribute<UsableDuringInitializationAttribute>()?.Usable ?? BaseType?.IsUsableDuringInitialization ?? false;

    /// <summary>Looks up the dictionary key type.</summary>
    /// <returns>The key type, or null.</returns>
    protected virtual XamlType LookupKeyType()
    {
        var parameters = AddMethod?.GetParameters();
        if (parameters?.Length == DictionaryArity)
        {
            return SchemaContext.GetXamlType(parameters[0].ParameterType);
        }

        return UnderlyingType is null ? BaseType?.KeyType : null;
    }

    /// <summary>Looks up the collection item type.</summary>
    /// <returns>The item type, or null.</returns>
    protected virtual XamlType LookupItemType()
    {
        var parameters = AddMethod?.GetParameters();
        if (parameters is { Length: > 0 })
        {
            return SchemaContext.GetXamlType(parameters[^1].ParameterType);
        }

        if (UnderlyingType?.IsArray == true)
        {
            return SchemaContext.GetXamlType(UnderlyingType.GetElementType());
        }

        return UnderlyingType is null ? BaseType?.ItemType : null;
    }

    /// <summary>Looks up the markup extension return type.</summary>
    /// <returns>The return type, or null.</returns>
    protected virtual XamlType LookupMarkupExtensionReturnType()
    {
        var type = Attribute<MarkupExtensionReturnTypeAttribute>()?.ReturnType;
        return type is null ? BaseType?.MarkupExtensionReturnType : SchemaContext.GetXamlType(type);
    }

    /// <summary>Looks up the content property.</summary>
    /// <returns>The content property, or null.</returns>
    protected virtual XamlMember LookupContentProperty()
    {
        var attribute = InheritedAttribute<ContentPropertyAttribute>();
        if (attribute is not null)
        {
            return string.IsNullOrEmpty(attribute.Name) ? null : PropertyOrUnknown(attribute.Name, false);
        }

        return AttributeProvider is not null ? null : BaseType?.ContentProperty;
    }

    /// <summary>Looks up a directive alias.</summary>
    /// <param name = "directive">The directive.</param>
    /// <returns>The property, or null.</returns>
    protected virtual XamlMember LookupAliasedProperty(XamlDirective directive)
    {
        var attribute = AliasAttribute(directive);
        if (attribute is not null)
        {
            var name = AliasAttributeName(attribute);
            return string.IsNullOrEmpty(name) ? null : PropertyOrUnknown(name, directive == XamlLanguage.Key);
        }

        return AttributeProvider is not null ? null : BaseType?.GetAliasedProperty(directive);
    }

    /// <summary>Looks up content wrappers.</summary>
    /// <returns>The wrapper types, or null.</returns>
    protected virtual IList<XamlType> LookupContentWrappers()
    {
        var wrappers = new List<XamlType>();
        foreach (var attribute in Attributes<ContentWrapperAttribute>())
        {
            wrappers.Add(SchemaContext.GetXamlType(attribute.ContentWrapper));
        }

        var inherited = BaseType?.ContentWrappers;
        if (wrappers.Count == 0)
        {
            return inherited;
        }

        if (inherited is not null)
        {
            wrappers.AddRange(inherited);
        }

        return wrappers.AsReadOnly();
    }

    /// <summary>Looks up allowed collection content types.</summary>
    /// <returns>The content types.</returns>
    protected virtual IList<XamlType> LookupAllowedContentTypes()
    {
        var types = new List<XamlType>
        {
            ItemType
        };
        if (ContentWrappers is not null)
        {
            foreach (var wrapper in ContentWrappers)
            {
                var content = wrapper.ContentProperty;
                if (content?.IsUnknown == false && !types.Contains(content.Type))
                {
                    types.Add(content.Type);
                }
            }
        }

        return types.AsReadOnly();
    }

    /// <summary>Looks up all nonattachable members.</summary>
    /// <returns>The reflected members.</returns>
    protected virtual IEnumerable<XamlMember> LookupAllMembers()
    {
        if (UnderlyingType is null)
        {
            return BaseType?.GetAllMembers();
        }

        var result = new List<XamlMember>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in Properties())
        {
            if (names.Add(property.Name) && ReflectedMember(property.Name)is { } member)
            {
                result.Add(member);
            }
        }

        foreach (var eventInfo in Events())
        {
            if (names.Add(eventInfo.Name) && ReflectedMember(eventInfo.Name)is { } member)
            {
                result.Add(member);
            }
        }

        return result;
    }

    /// <summary>Looks up a nonattachable member.</summary>
    /// <param name = "name">The member name.</param>
    /// <param name = "skipReadOnlyCheck">Whether to retain read-only scalar properties.</param>
    /// <returns>The reflected member, or null.</returns>
    protected virtual XamlMember LookupMember(string name, bool skipReadOnlyCheck)
    {
        if (UnderlyingType is null)
        {
            return skipReadOnlyCheck ? BaseType?.LookupMember(name, true) : BaseType?.GetMember(name);
        }

        var property = FindProperty(name);
        if (property is not null)
        {
            var member = SchemaContext.GetProperty(property);
            return !skipReadOnlyCheck && ExcludedReadOnly(member) ? null : member;
        }

        foreach (var eventInfo in Events())
        {
            if (eventInfo.Name == name)
            {
                return SchemaContext.GetEvent(eventInfo);
            }
        }

        return null;
    }

    /// <summary>Looks up all attachable members.</summary>
    /// <returns>The reflected members.</returns>
    protected virtual IEnumerable<XamlMember> LookupAllAttachableMembers()
    {
        if (UnderlyingType is null)
        {
            return BaseType?.GetAllAttachableMembers();
        }

        var result = new List<XamlMember>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var method in AttachableMethods())
        {
            var name = AttachedName(method);
            if (name is not null && names.Add(name))
            {
                result.Add(ReflectedAttachableMember(name));
            }
        }

        return result;
    }

    /// <summary>Looks up an attachable member.</summary>
    /// <param name = "name">The member name.</param>
    /// <returns>The reflected member, or null.</returns>
    protected virtual XamlMember LookupAttachableMember(string name)
    {
        if (UnderlyingType is null)
        {
            return BaseType?.GetAttachableMember(name);
        }

        var member = ReflectAttachableMember(name);
        return member?.IsReadOnly == true && !member.Type.IsUsableAsReadOnly ? null : member;
    }

    /// <summary>Looks up constructor parameter types.</summary>
    /// <param name = "parameterCount">The parameter count.</param>
    /// <returns>The parameter types, or null.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "Canonical positional lookup returns null when no constructor with that arity exists.")]
    protected virtual IList<XamlType> LookupPositionalParameters(int parameterCount)
    {
        if (UnderlyingType is null)
        {
            return null;
        }

        if (UnderlyingType == typeof(TypeExtension))
        {
            return parameterCount == 1 ? Array.AsReadOnly(new[] { SchemaContext.GetXamlType(typeof(Type)) }) : null;
        }

        var constructors = Cached("ConstructorsByArity", () =>
        {
            var result = new Dictionary<int, IList<XamlType>>();
            foreach (var constructor in Constructors())
            {
                var parameters = constructor.GetParameters();
                if (result.ContainsKey(parameters.Length))
                {
                    if (!SchemaContext.SupportMarkupExtensionsWithDuplicateArity)
                    {
                        throw new XamlSchemaException("The type has multiple constructors with the same arity.");
                    }
                }
                else
                {
                    var types = new Type[parameters.Length];
                    for (var index = 0; index < types.Length; index++)
                    {
                        types[index] = parameters[index].ParameterType;
                    }

                    result.Add(parameters.Length, MapTypes(types));
                }
            }

            return result;
        });
        return constructors.GetValueOrDefault(parameterCount);
    }

    /// <summary>Looks up the type converter.</summary>
    /// <returns>The type converter, or null.</returns>
    protected virtual XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        var attribute = Attribute<TypeConverterAttribute>();
        var converterType = ResolveAttributeType(attribute?.ConverterTypeName);
        if (converterType is not null)
        {
            return SchemaContext.GetValueConverter<TypeConverter>(converterType, null);
        }

        var inherited = BaseType?.TypeConverter;
        if (inherited is not null && inherited.TargetType?.UnderlyingType != typeof(object))
        {
            return inherited;
        }

        return UnderlyingType is null ? null : BuiltInTypeConverter(UnderlyingType);
    }

    /// <summary>Looks up the value serializer.</summary>
    /// <returns>The value serializer, or null.</returns>
    protected virtual XamlValueConverter<ValueSerializer> LookupValueSerializer()
    {
        var attribute = Attribute<ValueSerializerAttribute>();
        var converterType = attribute?.ValueSerializerType ?? ResolveAttributeType(attribute?.ValueSerializerTypeName);
        if (converterType is not null)
        {
            return SchemaContext.GetValueConverter<ValueSerializer>(converterType, null);
        }

        var inherited = BaseType?.ValueSerializer;
        if (inherited is not null)
        {
            return inherited;
        }

        var type = UnderlyingType;
        var nullable = type is null ? null : Nullable.GetUnderlyingType(type);
        if (nullable is not null)
        {
            return SchemaContext.GetXamlType(nullable).ValueSerializer;
        }

        return type == typeof(string) ? SchemaContext.GetValueConverter<ValueSerializer>(typeof(MS.Internal.Serialization.StringValueSerializer), null) : null;
    }

    /// <summary>Looks up the deferring loader.</summary>
    /// <returns>The deferring loader, or null.</returns>
    protected virtual XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
    {
        var attribute = Attribute<XamlDeferLoadAttribute>();
        var type = attribute?.LoaderType ?? ResolveAttributeType(attribute?.LoaderTypeName);
        return type is null ? BaseType?.DeferringLoader : SchemaContext.GetValueConverter<XamlDeferringLoader>(type, null);
    }

    /// <summary>Looks up the markup extension assignment handler.</summary>
    /// <returns>The handler, or null.</returns>
    protected virtual EventHandler<XamlSetMarkupExtensionEventArgs> LookupSetMarkupExtensionHandler()
    {
        var attribute = InheritedAttribute<XamlSetMarkupExtensionAttribute>();
        if (attribute is null)
        {
            return AttributeProvider is not null ? null : BaseType?.SetMarkupExtensionHandler;
        }

        return string.IsNullOrEmpty(attribute.XamlSetMarkupExtensionHandler) || UnderlyingType is null
            ? null
            : RPF.XamlSchemaMemberRegistry.CreateMarkupExtensionHandler(UnderlyingType, attribute.XamlSetMarkupExtensionHandler);
    }

    /// <summary>Looks up the type converter assignment handler.</summary>
    /// <returns>The handler, or null.</returns>
    protected virtual EventHandler<XamlSetTypeConverterEventArgs> LookupSetTypeConverterHandler()
    {
        var attribute = InheritedAttribute<XamlSetTypeConverterAttribute>();
        if (attribute is null)
        {
            return AttributeProvider is not null ? null : BaseType?.SetTypeConverterHandler;
        }

        return string.IsNullOrEmpty(attribute.XamlSetTypeConverterHandler) || UnderlyingType is null
            ? null
            : RPF.XamlSchemaMemberRegistry.CreateTypeConverterHandler(UnderlyingType, attribute.XamlSetTypeConverterHandler);
    }

    /// <summary>Resolves the accessible.</summary>
    /// <param name = "method">The method.</param>
    /// <returns>The resolved metadata value.</returns>
    private static bool Accessible(MethodBase method) => method is not null && (method.IsPublic || method.IsAssembly || method.IsFamily || method.IsFamilyOrAssembly);

    /// <summary>Resolves the attached name.</summary>
    /// <param name = "method">The method.</param>
    /// <returns>The resolved metadata value.</returns>
    private static string AttachedName(MethodInfo method)
    {
        var count = method.GetParameters().Length;
        if (method.Name.StartsWith("Get", StringComparison.Ordinal) && count == 1 && method.ReturnType != typeof(void))
        {
            return method.Name["Get".Length..];
        }

        return count != DictionaryArity ? null : AttachedWriteName(method);
    }

    /// <summary>Resolves the built in converter type.</summary>
    /// <param name = "type">The type.</param>
    /// <returns>The resolved metadata value.</returns>
    private static Type BuiltInConverterType(Type type)
    {
        if (BuiltInConverters.TryGetValue(type, out var converter))
        {
            return converter;
        }

        if (typeof(Delegate).IsAssignableFrom(type))
        {
            return typeof(EventConverter);
        }

        if (typeof(Type).IsAssignableFrom(type))
        {
            return typeof(Replacements.TypeTypeConverter);
        }

        if (typeof(Type[]).IsAssignableFrom(type))
        {
            return typeof(Replacements.TypeListConverter);
        }

        if (typeof(System.Globalization.CultureInfo).IsAssignableFrom(type))
        {
            return typeof(CultureInfoConverter);
        }

        return typeof(Uri).IsAssignableFrom(type) ? typeof(UriTypeConverter) : null;
    }

    /// <summary>Resolves the attached write name.</summary>
    /// <param name = "method">The accessor method.</param>
    /// <returns>The resolved metadata value.</returns>
    private static string AttachedWriteName(MethodInfo method)
    {
        var name = method.Name;
        if (name.StartsWith("Set", StringComparison.Ordinal))
        {
            return name["Set".Length..];
        }

        return name.StartsWith("Add", StringComparison.Ordinal) && name.EndsWith("Handler", StringComparison.Ordinal) && name.Length > "AddHandler".Length &&
            typeof(Delegate).IsAssignableFrom(method.GetParameters()[1].ParameterType)
            ? name["Add".Length..^"Handler".Length]
            : null;
    }

    /// <summary>Resolves the alias attribute name.</summary>
    /// <param name = "attribute">The attribute.</param>
    /// <returns>The resolved metadata value.</returns>
    private static string AliasAttributeName(Attribute attribute) => attribute switch
    {
        RuntimeNamePropertyAttribute name => name.Name,
        DictionaryKeyPropertyAttribute key => key.Name,
        UidPropertyAttribute uid => uid.Name,
        XmlLangPropertyAttribute lang => lang.Name,
        _ => null
    };

    /// <summary>Resolves the accessors agree.</summary>
    /// <param name = "getter">The getter.</param>
    /// <param name = "setter">The setter.</param>
    /// <returns>The resolved metadata value.</returns>
    private static bool AccessorsAgree(MethodInfo getter, MethodInfo setter) => getter.ReturnType == setter.GetParameters()[1].ParameterType &&
         getter.GetParameters()[0].ParameterType == setter.GetParameters()[0].ParameterType;

    /// <summary>Identifies scalar read-only properties excluded from ordinary lookup.</summary>
    /// <param name="member">The reflected property.</param>
    /// <returns>Whether ordinary lookup excludes the property.</returns>
    private static bool ExcludedReadOnly(XamlMember member) => member.IsReadOnly && !member.Type.IsUsableAsReadOnly;

    /// <summary>Resolves the named CLR property.</summary>
    /// <param name="name">The property name.</param>
    /// <returns>The reflected property, or null.</returns>
    private PropertyInfo FindProperty(string name)
    {
        foreach (var property in Properties())
        {
            if (property.Name == name)
            {
                return property;
            }
        }

        return null;
    }

    /// <summary>Resolves the reflect attachable member.</summary>
    /// <param name = "name">The name.</param>
    /// <returns>The resolved metadata value.</returns>
    private XamlMember ReflectAttachableMember(string name)
    {
        var getter = FindAttachedAccessor($"Get{name}", 1, true);
        var setter = FindAttachedAccessor($"Set{name}", DictionaryArity, false);
        if (getter is not null && setter is not null && !AccessorsAgree(getter, setter))
        {
            getter = null;
        }

        if (getter is not null || setter is not null)
        {
            return SchemaContext.GetAttachableProperty(name, getter, setter);
        }

        var adder = FindAttachedAccessor($"Add{name}Handler", DictionaryArity, false);
        if (adder is not null && !typeof(Delegate).IsAssignableFrom(adder.GetParameters()[1].ParameterType))
        {
            return null;
        }

        return adder is null ? null : SchemaContext.GetAttachableEvent(name, adder);
    }

    /// <summary>Resolves the attribute.</summary>
    /// <typeparam name = "T">The metadata value type.</typeparam>
    /// <returns>The resolved metadata value.</returns>
    private T Attribute<T>()
        where T : Attribute
    {
        using var attributes = Attributes<T>().GetEnumerator();
        return attributes.MoveNext() ? attributes.Current : null;
    }

    /// <summary>Resolves the attributes.</summary>
    /// <typeparam name = "T">The metadata value type.</typeparam>
    /// <returns>The resolved metadata value.</returns>
    private IEnumerable<T> Attributes<T>()
        where T : Attribute
    {
        var provider = AttributeProvider;
        if (provider is not null)
        {
            foreach (var attribute in provider.GetCustomAttributes(typeof(T), true))
            {
                yield return (T)attribute;
            }

            yield break;
        }

        if (UnderlyingType is null)
        {
            yield break;
        }

        foreach (var attribute in UnderlyingType.GetCustomAttributesData())
        {
            if (attribute.AttributeType != typeof(T))
            {
                continue;
            }

            var arguments = new object[attribute.ConstructorArguments.Count];
            for (var index = 0; index < arguments.Length; index++)
            {
                arguments[index] = attribute.ConstructorArguments[index].Value;
            }

            yield return (T)attribute.Constructor.Invoke(arguments);
        }
    }

    /// <summary>Reads reflected ordinary members from an initialized member table.</summary>
    /// <param name="name">The reflected member name.</param>
    /// <returns>The cached member or reflected lookup result.</returns>
    private XamlMember ReflectedMember(string name)
    {
        return _members.TryGetValue(name, out var cached) ? cached.Value : _members.GetOrAdd(name, new CacheValue<XamlMember>(LookupMember(name, false))).Value;
    }

    /// <summary>Reads reflected attachable members from an initialized member table.</summary>
    /// <param name="name">The reflected member name.</param>
    /// <returns>The cached member or reflected lookup result.</returns>
    private XamlMember ReflectedAttachableMember(string name)
    {
        return _attachableMembers.TryGetValue(name, out var cached) ? cached.Value : _attachableMembers.GetOrAdd(name, new CacheValue<XamlMember>(ReflectAttachableMember(name))).Value;
    }

    /// <summary>Resolves the inherited attribute.</summary>
    /// <typeparam name = "T">The metadata value type.</typeparam>
    /// <returns>The resolved metadata value.</returns>
    private T InheritedAttribute<T>()
        where T : Attribute
    {
        var attribute = Attribute<T>();
        return attribute is not null || AttributeProvider is not null ? attribute : BaseType?.InheritedAttribute<T>();
    }

    /// <summary>Resolves the resolve attribute type.</summary>
    /// <param name = "name">The name.</param>
    /// <returns>The resolved metadata value.</returns>
    private Type ResolveAttributeType(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled && RPF.XamlAttributeTypeNameRegistry.FallbackSwitchEnabled
            ? ResolveAttributeTypeWithReflection(name)
            : RPF.XamlAttributeTypeNameRegistry.ResolveRegistered(name, UnderlyingType?.Assembly);
    }

    /// <summary>Resolves an attribute name using the WPF-compatible lazy assembly fallback.</summary>
    /// <param name="name">The attribute type name.</param>
    /// <returns>The resolved type, or null when unavailable.</returns>
    [RequiresUnreferencedCode("Attribute type-name lookup requires the named type to be preserved.")]
    private Type ResolveAttributeTypeWithReflection(string name) => Type.GetType(name, false) ?? UnderlyingType?.Assembly.GetType(name, false);

    /// <summary>Resolves the property or unknown.</summary>
    /// <param name = "name">The name.</param>
    /// <param name = "readOnly">The read only.</param>
    /// <returns>The resolved metadata value.</returns>
    private XamlMember PropertyOrUnknown(string name, bool readOnly) => (readOnly ? LookupMember(name, true) : GetMember(name)) ?? new XamlMember(name, this, false);

    /// <summary>Resolves the constructors.</summary>
    /// <returns>The resolved metadata value.</returns>
    private IEnumerable<ConstructorInfo> Constructors()
    {
        if (UnderlyingType is null)
        {
            yield break;
        }

        foreach (var constructor in RPF.XamlSchemaMemberRegistry.GetConstructors(UnderlyingType, BindingFlags.Instance | BindingFlags.Public | (IsPublic ? 0 : BindingFlags.NonPublic)))
        {
            if (constructor.IsPublic || constructor.IsAssembly || constructor.IsFamilyOrAssembly)
            {
                yield return constructor;
            }
        }
    }

    /// <summary>Resolves the properties.</summary>
    /// <returns>The resolved metadata value.</returns>
    private IEnumerable<PropertyInfo> Properties()
    {
        foreach (var property in RPF.XamlSchemaMemberRegistry.GetProperties(UnderlyingType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (property.GetIndexParameters().Length == 0 && (Accessible(property.GetMethod) || Accessible(property.SetMethod)))
            {
                yield return property;
            }
        }
    }

    /// <summary>Resolves the events.</summary>
    /// <returns>The resolved metadata value.</returns>
    private IEnumerable<EventInfo> Events()
    {
        foreach (var eventInfo in RPF.XamlSchemaMemberRegistry.GetEvents(UnderlyingType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (Accessible(eventInfo.AddMethod))
            {
                yield return eventInfo;
            }
        }
    }

    /// <summary>Resolves the attachable methods.</summary>
    /// <returns>The resolved metadata value.</returns>
    private IEnumerable<MethodInfo> AttachableMethods()
    {
        foreach (var method in RPF.XamlSchemaMemberRegistry.GetMethods(UnderlyingType, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy))
        {
            if (Accessible(method))
            {
                yield return method;
            }
        }
    }

    /// <summary>Resolves the alias attribute.</summary>
    /// <param name = "directive">The directive.</param>
    /// <returns>The resolved metadata value.</returns>
    private Attribute AliasAttribute(XamlDirective directive)
    {
        if (directive == XamlLanguage.Name)
        {
            return InheritedAttribute<RuntimeNamePropertyAttribute>();
        }

        if (directive == XamlLanguage.Key)
        {
            return InheritedAttribute<DictionaryKeyPropertyAttribute>();
        }

        if (directive == XamlLanguage.Uid)
        {
            return InheritedAttribute<UidPropertyAttribute>();
        }

        return directive == XamlLanguage.Lang ? InheritedAttribute<XmlLangPropertyAttribute>() : null;
    }

    /// <summary>Resolves the find attached accessor.</summary>
    /// <param name = "name">The name.</param>
    /// <param name = "count">The count.</param>
    /// <param name = "returnsValue">The returns value.</param>
    /// <returns>The resolved metadata value.</returns>
    private MethodInfo FindAttachedAccessor(string name, int count, bool returnsValue)
    {
        foreach (var method in AttachableMethods())
        {
            if (method.Name == name && method.GetParameters().Length == count && (!returnsValue || method.ReturnType != typeof(void)))
            {
                return method;
            }
        }

        return null;
    }

    /// <summary>Resolves the has constructors.</summary>
    /// <returns>The resolved metadata value.</returns>
    private bool HasConstructors()
    {
        using var constructors = Constructors().GetEnumerator();
        return constructors.MoveNext();
    }

    /// <summary>Resolves the built in type converter.</summary>
    /// <param name = "type">The type.</param>
    /// <returns>The resolved metadata value.</returns>
    private XamlValueConverter<TypeConverter> BuiltInTypeConverter(Type type)
    {
        if (type.IsEnum)
        {
            return SchemaContext.GetValueConverter<TypeConverter>(typeof(EnumConverter), this);
        }

        var nullable = Nullable.GetUnderlyingType(type);
        if (nullable is not null)
        {
            return SchemaContext.GetXamlType(nullable).TypeConverter;
        }

        if (type == typeof(object))
        {
            return SchemaContext.GetValueConverter<TypeConverter>(null, XamlLanguage.Object);
        }

        var converterType = BuiltInConverterType(type);
        return converterType is null ? null : SchemaContext.GetValueConverter<TypeConverter>(converterType, null);
    }
}
