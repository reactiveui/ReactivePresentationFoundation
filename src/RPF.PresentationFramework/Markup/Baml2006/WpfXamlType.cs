// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Input;
using System.Xaml;
using System.Xaml.Schema;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Describes a CLR type using WPF dependency property and routed event metadata.</summary>
internal class WpfXamlType : XamlType, IXamlRegisteredConverter
{
    /// <summary>The cache of regular members.</summary>
    private readonly ConcurrentDictionary<string, XamlMember> _members = new(StringComparer.Ordinal);

    /// <summary>The cache of attachable members.</summary>
    private readonly ConcurrentDictionary<string, XamlMember> _attachableMembers = new(StringComparer.Ordinal);

    /// <summary>Whether this type uses the historical WPF XAML member rules.</summary>
    private readonly bool _useV3Rules;

    /// <summary>Initializes a new instance of the <see cref="WpfXamlType"/> class.</summary>
    /// <param name="type">The CLR type represented by this descriptor.</param>
    /// <param name="schema">The owning schema context.</param>
    /// <param name="useV3Rules">Whether to use the historical WPF XAML collection rules.</param>
    internal WpfXamlType(Type type, XamlSchemaContext schema, bool useV3Rules = false)
        : base(type, schema)
    {
        _useV3Rules = useV3Rules;
    }

    /// <inheritdoc/>
    TypeConverter IXamlRegisteredConverter.GetRegisteredConverter() => RPF.RuntimeTypeRegistry.GetConverter(UnderlyingType);

    /// <summary>Gets the inherited reflection member without applying WPF metadata wrapping.</summary>
    /// <param name="name">The local member name.</param>
    /// <param name="isAttachable">Whether to search for an attached member.</param>
    /// <returns>The reflected base member, or null if none was discovered.</returns>
    internal XamlMember FindBaseXamlMember(string name, bool isAttachable)
    {
        return isAttachable ? base.LookupAttachableMember(name) : base.LookupMember(name, true);
    }

    /// <summary>Supplies WPF's command converter for canonical command types.</summary>
    /// <returns>The command converter or the ordinary type converter.</returns>
    protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        if (UnderlyingType == typeof(ICommand) || UnderlyingType == typeof(RoutedCommand) || UnderlyingType == typeof(RoutedUICommand))
        {
            return new WpfRuntimeFactoryConverter(typeof(CommandConverter), null, null, static () => new CommandConverter());
        }

        var converter = base.LookupTypeConverter();
        return converter?.ConverterType == typeof(CommandConverter)
            ? new WpfRuntimeFactoryConverter(converter.ConverterType, converter.TargetType, converter.Name, static () => new CommandConverter())
            : converter;
    }

    /// <summary>Creates an invoker using a direct constructor for supported framework types.</summary>
    /// <returns>The runtime factory invoker or the ordinary CLR invoker.</returns>
    protected override XamlTypeInvoker LookupInvoker() =>
        WpfKnownTypes.TryGetRuntimeFactory(UnderlyingType, out var factory)
            ? new WpfRuntimeFactoryInvoker(this, factory)
            : base.LookupInvoker();

    /// <summary>Gets the content property with WPF's content-member behavior.</summary>
    /// <returns>The content member, if one is declared.</returns>
    protected override XamlMember LookupContentProperty()
    {
        XamlMember member = base.LookupContentProperty();
        return member is WpfXamlMember wpfMember ? wpfMember.AsContentProperty : member;
    }

    /// <summary>Determines whether this type establishes an XAML name scope.</summary>
    /// <returns>Whether this type is a name scope.</returns>
    protected override bool LookupIsNameScope()
    {
        if (UnderlyingType == typeof(ResourceDictionary))
        {
            return false;
        }

        return typeof(ResourceDictionary).IsAssignableFrom(UnderlyingType) ? HasCustomNameScopeImplementation() : base.LookupIsNameScope();
    }

    /// <summary>Looks up and caches a regular property or routed event member.</summary>
    /// <param name="name">The member name.</param>
    /// <param name="skipReadOnlyCheck">Whether a read-only member may be returned.</param>
    /// <returns>The WPF-aware member, or null when no member exists.</returns>
    protected override XamlMember LookupMember(string name, bool skipReadOnlyCheck)
    {
        return _members.TryGetValue(name, out XamlMember cached)
            ? cached
            : FindMember(name, false, skipReadOnlyCheck);
    }

    /// <summary>Looks up and caches an attached property or routed event member.</summary>
    /// <param name="name">The member name.</param>
    /// <returns>The WPF-aware member, or null when no member exists.</returns>
    protected override XamlMember LookupAttachableMember(string name)
    {
        return _attachableMembers.TryGetValue(name, out XamlMember cached)
            ? cached
            : FindMember(name, true, false);
    }

    /// <summary>Returns all reflected members with WPF dependency and routed metadata applied.</summary>
    /// <returns>The WPF-aware member list.</returns>
    protected override IEnumerable<XamlMember> LookupAllMembers()
    {
        List<XamlMember> members = new();
        foreach (XamlMember reflected in base.LookupAllMembers())
        {
            members.Add(reflected is WpfXamlMember ? reflected : GetMember(reflected.Name));
        }

        return members;
    }

    /// <summary>Applies WPF collection rules when requested, then delegates ordinary collection discovery.</summary>
    /// <returns>The collection kind for the underlying CLR type.</returns>
    protected override XamlCollectionKind LookupCollectionKind()
    {
        if (!_useV3Rules)
        {
            return base.LookupCollectionKind();
        }

        if (UnderlyingType.IsArray)
        {
            return XamlCollectionKind.Array;
        }

        if (typeof(IDictionary).IsAssignableFrom(UnderlyingType))
        {
            return XamlCollectionKind.Dictionary;
        }

        return typeof(IList).IsAssignableFrom(UnderlyingType) || IsXmlNamespaceMappingCollection(UnderlyingType)
            ? XamlCollectionKind.Collection
            : XamlCollectionKind.None;
    }

    /// <summary>Adds a discovered member to a cache while preserving the winning descriptor.</summary>
    /// <param name="cache">The member cache.</param>
    /// <param name="name">The cache key.</param>
    /// <param name="member">The discovered member.</param>
    /// <returns>The cached member, or null.</returns>
    private static XamlMember CacheMember(ConcurrentDictionary<string, XamlMember> cache, string name, XamlMember member)
    {
        return member is null ? null : cache.GetOrAdd(name, member);
    }

    /// <summary>Checks the legacy XML namespace mapping collection exception.</summary>
    /// <param name="type">The collection type.</param>
    /// <returns>Whether the type derives from the XML namespace mapping collection.</returns>
    private static bool IsXmlNamespaceMappingCollection(Type type)
    {
        return typeof(System.Windows.Data.XmlNamespaceMappingCollection).IsAssignableFrom(type);
    }

    /// <summary>Checks whether a resource dictionary subtype overrides name registration.</summary>
    /// <returns>True when a subtype provides its own name-scope registration.</returns>
    private bool HasCustomNameScopeImplementation()
    {
        InterfaceMapping map = UnderlyingType.GetInterfaceMap(typeof(System.Windows.Markup.INameScope));
        foreach (MethodInfo method in map.TargetMethods)
        {
            if (method.Name.Contains("RegisterName", StringComparison.Ordinal))
            {
                return method.DeclaringType != typeof(ResourceDictionary);
            }
        }

        return false;
    }

    /// <summary>Discovers a member through WPF metadata and ordinary reflection.</summary>
    /// <param name="name">The member name.</param>
    /// <param name="isAttachable">Whether the requested member is attachable.</param>
    /// <param name="skipReadOnlyCheck">Whether a read-only member may be returned.</param>
    /// <returns>The member, or null when it is not available.</returns>
    private XamlMember FindMember(string name, bool isAttachable, bool skipReadOnlyCheck)
    {
        DependencyProperty dependencyProperty = DependencyProperty.FromName(name, UnderlyingType);
        if (dependencyProperty is not null)
        {
            XamlMember member = FindDependencyPropertyMember(name, dependencyProperty, isAttachable, skipReadOnlyCheck);
            if (member is not null)
            {
                return CacheMember(member.IsAttachable ? _attachableMembers : _members, name, member);
            }
        }

        RoutedEvent routedEvent = EventManager.GetRoutedEventFromName(name, UnderlyingType);
        if (routedEvent is not null)
        {
            XamlMember member = FindRoutedEventMember(name, routedEvent, isAttachable, skipReadOnlyCheck);
            if (member is not null)
            {
                return CacheMember(_members, name, member);
            }
        }

        return isAttachable ? base.LookupAttachableMember(name) : FindClrMember(name, skipReadOnlyCheck);
    }

    /// <summary>Resolves a CLR property while retaining canonical known-member invocation.</summary>
    /// <param name="name">The regular CLR member name.</param>
    /// <param name="skipReadOnlyCheck">Whether a read-only member may be returned.</param>
    /// <returns>The reflected or known framework member, when available.</returns>
    private XamlMember FindClrMember(string name, bool skipReadOnlyCheck)
    {
        XamlMember reflected = base.LookupMember(name, skipReadOnlyCheck);
        if (reflected?.UnderlyingMember is PropertyInfo property)
        {
            if (property.DeclaringType == typeof(RichTextBox) && name == nameof(RichTextBox.Document))
            {
                return CacheMember(_members, name, new WpfRichTextBoxDocumentMember(property, SchemaContext));
            }

            if (property.DeclaringType == typeof(ResourceDictionary) && name == nameof(ResourceDictionary.Source))
            {
                return CacheMember(_members, name, new WpfResourceDictionarySourceMember(property, SchemaContext));
            }
        }

        return reflected ?? CacheMember(_members, name, WpfKnownTypes.GetRuntimeContentMember(this, name) ?? WpfKnownTypes.GetRuntimeClrMember(this, name));
    }

    /// <summary>Builds a WPF member wrapper for a registered dependency property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="dependencyProperty">The registered dependency property.</param>
    /// <param name="isAttachable">Whether an attached property was requested.</param>
    /// <param name="skipReadOnlyCheck">Whether a read-only member may be returned.</param>
    /// <returns>The member wrapper, or null when reflection rejects the requested form.</returns>
    private WpfXamlMember FindDependencyPropertyMember(string name, DependencyProperty dependencyProperty, bool isAttachable, bool skipReadOnlyCheck)
    {
        XamlMember reflected = FindDependencyPropertyAccessor(name, isAttachable, skipReadOnlyCheck);
        if (reflected is not null)
        {
            return WrapDependencyProperty(dependencyProperty, reflected);
        }

        return isAttachable ? null : new WpfXamlMember(dependencyProperty, false, SchemaContext, _useV3Rules);
    }

    /// <summary>Finds the CLR property or attached accessors associated with a dependency property.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="isAttachable">Whether only attached accessors are requested.</param>
    /// <param name="skipReadOnlyCheck">Whether a read-only member may be returned.</param>
    /// <returns>The reflected member, or null if no matching accessors exist.</returns>
    private XamlMember FindDependencyPropertyAccessor(string name, bool isAttachable, bool skipReadOnlyCheck)
    {
        return isAttachable
            ? base.LookupAttachableMember(name)
            : base.LookupMember(name, skipReadOnlyCheck) ?? base.LookupAttachableMember(name);
    }

    /// <summary>Wraps a dependency property together with its discovered CLR accessors.</summary>
    /// <param name="dependencyProperty">The registered dependency property.</param>
    /// <param name="reflected">The reflected member supplying accessors.</param>
    /// <returns>The WPF member wrapper.</returns>
    [SuppressMessage("Compatibility", "RCS1079", Justification = "WPF deliberately throws NotImplementedException when a dependency property's reflected member is not a CLR property.")]
    [SuppressMessage("Compatibility", "SST2485", Justification = "This preserves the pinned WPF failure contract for a dependency-property/CLR-event name collision.")]
    private WpfXamlMember WrapDependencyProperty(DependencyProperty dependencyProperty, XamlMember reflected)
    {
        if (reflected.IsAttachable)
        {
            return new(
                dependencyProperty,
                reflected.Invoker.UnderlyingGetter,
                reflected.Invoker.UnderlyingSetter,
                SchemaContext,
                _useV3Rules);
        }

        return reflected.UnderlyingMember is PropertyInfo propertyInfo
            ? new WpfXamlMember(dependencyProperty, propertyInfo, SchemaContext, _useV3Rules)
            : throw new NotImplementedException();
    }

    /// <summary>Builds a WPF member wrapper for a registered routed event.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="routedEvent">The registered routed event.</param>
    /// <param name="isAttachable">Whether an attached event was requested.</param>
    /// <param name="skipReadOnlyCheck">Whether a read-only reflected member may be returned.</param>
    /// <returns>The member wrapper.</returns>
    private WpfXamlMember FindRoutedEventMember(string name, RoutedEvent routedEvent, bool isAttachable, bool skipReadOnlyCheck)
    {
        XamlMember reflected = FindRoutedEventAccessor(name, isAttachable, skipReadOnlyCheck);
        return reflected is null
            ? new WpfXamlMember(routedEvent, isAttachable, SchemaContext, _useV3Rules)
            : WrapRoutedEvent(routedEvent, reflected);
    }

    /// <summary>Finds the reflection member used by a routed event lookup.</summary>
    /// <param name="name">The event name.</param>
    /// <param name="isAttachable">Whether attached accessors are preferred.</param>
    /// <param name="skipReadOnlyCheck">Whether read-only reflection members are included.</param>
    /// <returns>The discovered reflection member, or null.</returns>
    private XamlMember FindRoutedEventAccessor(string name, bool isAttachable, bool skipReadOnlyCheck)
    {
        XamlMember reflected = isAttachable
            ? base.LookupAttachableMember(name)
            : base.LookupMember(name, skipReadOnlyCheck) ?? base.LookupAttachableMember(name);

        return isAttachable && reflected is null
            ? base.LookupMember(name, skipReadOnlyCheck)
            : reflected;
    }

    /// <summary>Creates a WPF routed-event member using the reflected event or accessor.</summary>
    /// <param name="routedEvent">The registered event.</param>
    /// <param name="reflected">The reflected event or attached accessor.</param>
    /// <returns>The WPF routed-event member.</returns>
    private WpfXamlMember WrapRoutedEvent(RoutedEvent routedEvent, XamlMember reflected)
    {
        return reflected.IsAttachable
            ? new(routedEvent, (MethodInfo)reflected.UnderlyingMember, SchemaContext, _useV3Rules)
            : new(routedEvent, (EventInfo)reflected.UnderlyingMember, SchemaContext, _useV3Rules);
    }
}
