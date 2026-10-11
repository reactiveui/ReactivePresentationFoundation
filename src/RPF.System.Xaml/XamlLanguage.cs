// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;
using System.Xaml.Schema;

[assembly: XmlnsDefinition(System.Xaml.XamlLanguage.Xaml2006Namespace, "System.Windows.Markup")]

namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides the built-in XAML types, namespaces, and directives.</summary>
public static class XamlLanguage
{
    /// <summary>The XAML 2006 language namespace.</summary>
    [SuppressMessage("Style", "SST2311", Justification = "The canonical XAML language namespace is a public constant.")]
    public const string Xaml2006Namespace = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The XML 1998 language namespace.</summary>
    [SuppressMessage("Style", "SST2311", Justification = "The canonical XML language namespace is a public constant.")]
    public const string Xml1998Namespace = "http://www.w3.org/XML/1998/namespace";

    /// <summary>The immutable XAML namespace collection.</summary>
    private static readonly ReadOnlyCollection<string> s_xamlNamespaces = new([Xaml2006Namespace]);

    /// <summary>The immutable XML namespace collection.</summary>
    private static readonly ReadOnlyCollection<string> s_xmlNamespaces = new([Xml1998Namespace]);

    /// <summary>The shared language descriptor context.</summary>
    private static readonly Lazy<XamlSchemaContext> s_context = new(static () => new(
        [typeof(XamlLanguage).Assembly, typeof(MarkupExtension).Assembly],
        new XamlSchemaContextSettings { SupportMarkupExtensionsWithDuplicateArity = true }));

    /// <summary>The ordered built-in type collection.</summary>
    private static readonly Lazy<ReadOnlyCollection<XamlType>> s_allTypes = new(static () => new(
    [
        Array,
        Member,
        Null,
        Property,
        Reference,
        Static,
        Type,
        String,
        Double,
        Int16,
        Int32,
        Int64,
        Boolean,
        XData,
        Object,
        Char,
        Single,
        Byte,
        Decimal,
        Uri,
        TimeSpan,
    ]));

    /// <summary>The cached Arguments directive.</summary>
    private static readonly Lazy<XamlDirective> s_arguments = new(static () => CreateDirective(
        nameof(Arguments),
        typeof(List<object>),
        null,
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached AsyncRecords directive.</summary>
    private static readonly Lazy<XamlDirective> s_asyncRecords = new(static () => CreateDirective(
        nameof(AsyncRecords),
        typeof(string),
        typeof(Int32Converter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached Class directive.</summary>
    private static readonly Lazy<XamlDirective> s_class = new(static () => CreateDirective(
        nameof(Class),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached Code directive.</summary>
    private static readonly Lazy<XamlDirective> s_code = new(static () => CreateDirective(
        nameof(Code),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached ClassModifier directive.</summary>
    private static readonly Lazy<XamlDirective> s_classModifier = new(static () => CreateDirective(
        nameof(ClassModifier),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached ConnectionId directive.</summary>
    private static readonly Lazy<XamlDirective> s_connectionId = new(static () => CreateDirective(
        nameof(ConnectionId),
        typeof(string),
        typeof(Int32Converter),
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached FactoryMethod directive.</summary>
    private static readonly Lazy<XamlDirective> s_factoryMethod = new(static () => CreateDirective(
        nameof(FactoryMethod),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached FieldModifier directive.</summary>
    private static readonly Lazy<XamlDirective> s_fieldModifier = new(static () => CreateDirective(
        nameof(FieldModifier),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached Key directive.</summary>
    private static readonly Lazy<XamlDirective> s_key = new(static () => CreateDirective(
        nameof(Key),
        typeof(object),
        typeof(StringConverter),
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached _Initialization directive.</summary>
    private static readonly Lazy<XamlDirective> s_initialization = new(static () => CreateDirective(
        "_Initialization",
        typeof(object),
        null,
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached _Items directive.</summary>
    private static readonly Lazy<XamlDirective> s_items = new(static () => CreateDirective(
        "_Items",
        typeof(List<object>),
        null,
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached Members directive.</summary>
    private static readonly Lazy<XamlDirective> s_members = new(static () => CreateDirective(
        nameof(Members),
        typeof(List<MemberDefinition>),
        null,
        AllowedMemberLocations.MemberElement,
        false,
        false));

    /// <summary>The cached ClassAttributes directive.</summary>
    private static readonly Lazy<XamlDirective> s_classAttributes = new(static () => CreateDirective(
        nameof(ClassAttributes),
        typeof(List<Attribute>),
        null,
        AllowedMemberLocations.MemberElement,
        false,
        false));

    /// <summary>The cached Name directive.</summary>
    private static readonly Lazy<XamlDirective> s_name = new(static () => CreateDirective(
        nameof(Name),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached _PositionalParameters directive.</summary>
    private static readonly Lazy<XamlDirective> s_positionalParameters = new(static () => CreateDirective(
        "_PositionalParameters",
        typeof(List<object>),
        null,
        AllowedMemberLocations.Any,
        false,
        false));

    /// <summary>The cached Shared directive.</summary>
    private static readonly Lazy<XamlDirective> s_shared = new(static () => CreateDirective(
        nameof(Shared),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached Subclass directive.</summary>
    private static readonly Lazy<XamlDirective> s_subclass = new(static () => CreateDirective(
        nameof(Subclass),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached SynchronousMode directive.</summary>
    private static readonly Lazy<XamlDirective> s_synchronousMode = new(static () => CreateDirective(
        nameof(SynchronousMode),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached TypeArguments directive.</summary>
    private static readonly Lazy<XamlDirective> s_typeArguments = new(static () => CreateDirective(
        nameof(TypeArguments),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached Uid directive.</summary>
    private static readonly Lazy<XamlDirective> s_uid = new(static () => CreateDirective(
        nameof(Uid),
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        false));

    /// <summary>The cached _UnknownContent directive.</summary>
    private static readonly Lazy<XamlDirective> s_unknownContent = new(static () => CreateDirective(
        "_UnknownContent",
        typeof(object),
        null,
        AllowedMemberLocations.MemberElement,
        true,
        false));

    /// <summary>The cached base directive.</summary>
    private static readonly Lazy<XamlDirective> s_base = new(static () => CreateDirective(
        "base",
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        true));

    /// <summary>The cached lang directive.</summary>
    private static readonly Lazy<XamlDirective> s_lang = new(static () => CreateDirective(
        "lang",
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        true));

    /// <summary>The cached space directive.</summary>
    private static readonly Lazy<XamlDirective> s_space = new(static () => CreateDirective(
        "space",
        typeof(string),
        typeof(StringConverter),
        AllowedMemberLocations.Attribute,
        false,
        true));

    /// <summary>The ordered built-in directive collection.</summary>
    private static readonly Lazy<ReadOnlyCollection<XamlDirective>> s_allDirectives = new(static () => new(
    [
        Arguments,
        AsyncRecords,
        Class,
        Code,
        ClassModifier,
        ConnectionId,
        FactoryMethod,
        FieldModifier,
        Key,
        Initialization,
        Items,
        Members,
        ClassAttributes,
        Name,
        PositionalParameters,
        Shared,
        Subclass,
        SynchronousMode,
        TypeArguments,
        Uid,
        UnknownContent,
        Base,
        Lang,
        Space,
    ]));

    /// <summary>Gets the immutable XAML language namespace list.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical property metadata.")]
    public static IList<string> XamlNamespaces => s_xamlNamespaces;

    /// <summary>Gets the immutable XML language namespace list.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical property metadata.")]
    public static IList<string> XmlNamespaces => s_xmlNamespaces;

    /// <summary>Gets the built-in Array descriptor.</summary>
    public static XamlType Array => s_context.Value.GetXamlType(typeof(ArrayExtension));

    /// <summary>Gets the built-in Member descriptor.</summary>
    public static XamlType Member => s_context.Value.GetXamlType(typeof(MemberDefinition));

    /// <summary>Gets the built-in Null descriptor.</summary>
    public static XamlType Null => s_context.Value.GetXamlType(typeof(NullExtension));

    /// <summary>Gets the built-in Property descriptor.</summary>
    public static XamlType Property => s_context.Value.GetXamlType(typeof(PropertyDefinition));

    /// <summary>Gets the built-in Reference descriptor.</summary>
    public static XamlType Reference => s_context.Value.GetXamlType(typeof(Reference));

    /// <summary>Gets the built-in Static descriptor.</summary>
    public static XamlType Static => s_context.Value.GetXamlType(typeof(StaticExtension));

    /// <summary>Gets the built-in Type descriptor.</summary>
    public static XamlType Type => s_context.Value.GetXamlType(typeof(TypeExtension));

    /// <summary>Gets the built-in String descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType String => s_context.Value.GetXamlType(typeof(string));

    /// <summary>Gets the built-in Double descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Double => s_context.Value.GetXamlType(typeof(double));

    /// <summary>Gets the built-in Int16 descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Int16 => s_context.Value.GetXamlType(typeof(short));

    /// <summary>Gets the built-in Int32 descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Int32 => s_context.Value.GetXamlType(typeof(int));

    /// <summary>Gets the built-in Int64 descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Int64 => s_context.Value.GetXamlType(typeof(long));

    /// <summary>Gets the built-in Boolean descriptor.</summary>
    public static XamlType Boolean => s_context.Value.GetXamlType(typeof(bool));

    /// <summary>Gets the built-in XData descriptor.</summary>
    public static XamlType XData => s_context.Value.GetXamlType(typeof(XData));

    /// <summary>Gets the built-in Object descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Object => s_context.Value.GetXamlType(typeof(object));

    /// <summary>Gets the built-in Char descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Char => s_context.Value.GetXamlType(typeof(char));

    /// <summary>Gets the built-in Single descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Single => s_context.Value.GetXamlType(typeof(float));

    /// <summary>Gets the built-in Byte descriptor.</summary>
    public static XamlType Byte => s_context.Value.GetXamlType(typeof(byte));

    /// <summary>Gets the built-in Decimal descriptor.</summary>
    [SuppressMessage("Naming", "CA1720", Justification = "The canonical XAML language property names identify CLR primitive types.")]
    public static XamlType Decimal => s_context.Value.GetXamlType(typeof(decimal));

    /// <summary>Gets the built-in Uri descriptor.</summary>
    public static XamlType Uri => s_context.Value.GetXamlType(typeof(Uri));

    /// <summary>Gets the built-in TimeSpan descriptor.</summary>
    public static XamlType TimeSpan => s_context.Value.GetXamlType(typeof(TimeSpan));

    /// <summary>Gets the ordered collection of built-in types.</summary>
    public static ReadOnlyCollection<XamlType> AllTypes => s_allTypes.Value;

    /// <summary>Gets the Arguments directive.</summary>
    public static XamlDirective Arguments => s_arguments.Value;

    /// <summary>Gets the AsyncRecords directive.</summary>
    public static XamlDirective AsyncRecords => s_asyncRecords.Value;

    /// <summary>Gets the Class directive.</summary>
    public static XamlDirective Class => s_class.Value;

    /// <summary>Gets the Code directive.</summary>
    public static XamlDirective Code => s_code.Value;

    /// <summary>Gets the ClassModifier directive.</summary>
    public static XamlDirective ClassModifier => s_classModifier.Value;

    /// <summary>Gets the ConnectionId directive.</summary>
    public static XamlDirective ConnectionId => s_connectionId.Value;

    /// <summary>Gets the FactoryMethod directive.</summary>
    public static XamlDirective FactoryMethod => s_factoryMethod.Value;

    /// <summary>Gets the FieldModifier directive.</summary>
    public static XamlDirective FieldModifier => s_fieldModifier.Value;

    /// <summary>Gets the Key directive.</summary>
    public static XamlDirective Key => s_key.Value;

    /// <summary>Gets the _Initialization directive.</summary>
    public static XamlDirective Initialization => s_initialization.Value;

    /// <summary>Gets the _Items directive.</summary>
    public static XamlDirective Items => s_items.Value;

    /// <summary>Gets the Members directive.</summary>
    public static XamlDirective Members => s_members.Value;

    /// <summary>Gets the ClassAttributes directive.</summary>
    public static XamlDirective ClassAttributes => s_classAttributes.Value;

    /// <summary>Gets the Name directive.</summary>
    public static XamlDirective Name => s_name.Value;

    /// <summary>Gets the _PositionalParameters directive.</summary>
    public static XamlDirective PositionalParameters => s_positionalParameters.Value;

    /// <summary>Gets the Shared directive.</summary>
    public static XamlDirective Shared => s_shared.Value;

    /// <summary>Gets the Subclass directive.</summary>
    public static XamlDirective Subclass => s_subclass.Value;

    /// <summary>Gets the SynchronousMode directive.</summary>
    public static XamlDirective SynchronousMode => s_synchronousMode.Value;

    /// <summary>Gets the TypeArguments directive.</summary>
    public static XamlDirective TypeArguments => s_typeArguments.Value;

    /// <summary>Gets the Uid directive.</summary>
    public static XamlDirective Uid => s_uid.Value;

    /// <summary>Gets the _UnknownContent directive.</summary>
    public static XamlDirective UnknownContent => s_unknownContent.Value;

    /// <summary>Gets the base directive.</summary>
    public static XamlDirective Base => s_base.Value;

    /// <summary>Gets the lang directive.</summary>
    public static XamlDirective Lang => s_lang.Value;

    /// <summary>Gets the space directive.</summary>
    public static XamlDirective Space => s_space.Value;

    /// <summary>Gets the ordered collection of built-in directives.</summary>
    public static ReadOnlyCollection<XamlDirective> AllDirectives => s_allDirectives.Value;

    /// <summary>Gets the XAML alias for a CLR definition type.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>The alias, or null.</returns>
    internal static string TypeAlias(Type type)
    {
        if (type == typeof(MemberDefinition))
        {
            return nameof(Member);
        }

        return type == typeof(PropertyDefinition) ? nameof(Property) : null;
    }

    /// <summary>Determines whether a CLR type belongs to the language type table.</summary>
    /// <param name="type">The CLR type.</param>
    /// <returns>Whether the type is a language built-in.</returns>
    internal static bool IsBuiltInType(Type type)
    {
        foreach (XamlType known in AllTypes)
        {
            if (known.UnderlyingType == type)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Looks up a built-in descriptor by namespace and name.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <param name="name">The type name.</param>
    /// <returns>The descriptor, or null.</returns>
    internal static XamlType LookupXamlType(string xmlns, string name)
    {
        return xmlns == Xaml2006Namespace ? name switch
        {
            nameof(Array) or "ArrayExtension" => Array,
            nameof(Member) => Member,
            nameof(Null) or "NullExtension" => Null,
            nameof(Property) => Property,
            nameof(Reference) or "ReferenceExtension" => Reference,
            nameof(Static) or "StaticExtension" => Static,
            nameof(Type) or "TypeExtension" => Type,
            nameof(String) => String,
            nameof(Double) => Double,
            nameof(Int16) => Int16,
            nameof(Int32) => Int32,
            nameof(Int64) => Int64,
            nameof(Boolean) => Boolean,
            nameof(XData) => XData,
            nameof(Object) => Object,
            nameof(Char) => Char,
            nameof(Single) => Single,
            nameof(Byte) => Byte,
            nameof(Decimal) => Decimal,
            nameof(Uri) => Uri,
            nameof(TimeSpan) => TimeSpan,
            _ => null,
        } : null;
    }

    /// <summary>Looks up a language directive by namespace and name.</summary>
    /// <param name="xmlns">The namespace URI.</param>
    /// <param name="name">The directive name.</param>
    /// <returns>The directive, or null.</returns>
    internal static XamlDirective LookupDirective(string xmlns, string name)
    {
        if (xmlns == Xaml2006Namespace)
        {
            return name switch
            {
                nameof(Arguments) => Arguments,
                nameof(AsyncRecords) => AsyncRecords,
                nameof(Class) => Class,
                nameof(Code) => Code,
                nameof(ClassModifier) => ClassModifier,
                nameof(ConnectionId) => ConnectionId,
                nameof(FactoryMethod) => FactoryMethod,
                nameof(FieldModifier) => FieldModifier,
                nameof(Key) => Key,
                "_Initialization" => Initialization,
                "_Items" => Items,
                nameof(Members) => Members,
                nameof(ClassAttributes) => ClassAttributes,
                nameof(Name) => Name,
                "_PositionalParameters" => PositionalParameters,
                nameof(Shared) => Shared,
                nameof(Subclass) => Subclass,
                nameof(SynchronousMode) => SynchronousMode,
                nameof(TypeArguments) => TypeArguments,
                nameof(Uid) => Uid,
                "_UnknownContent" => UnknownContent,
                _ => null,
            };
        }

        return xmlns == Xml1998Namespace ? name switch
            {
                "base" => Base,
                "lang" => Lang,
                "space" => Space,
                _ => null,
            } : null;
    }

    /// <summary>Creates a directive using the shared language descriptors.</summary>
    /// <param name="name">The directive name.</param>
    /// <param name="type">The CLR value type.</param>
    /// <param name="converterType">The converter implementation.</param>
    /// <param name="location">The permitted member locations.</param>
    /// <param name="unknown">Whether this is the unknown-content directive.</param>
    /// <param name="xml">Whether this is an XML language directive.</param>
    /// <returns>The directive descriptor.</returns>
    private static XamlDirective CreateDirective(string name, Type type, Type converterType, AllowedMemberLocations location, bool unknown, bool xml)
    {
        XamlValueConverter<TypeConverter> converter = converterType is null
            ? null
            : s_context.Value.GetValueConverter<TypeConverter>(converterType, null);
        IList<string> namespaces = xml ? XmlNamespaces : XamlNamespaces;
        return new(namespaces, name, s_context.Value.GetXamlType(type), converter, location, unknown);
    }
}
