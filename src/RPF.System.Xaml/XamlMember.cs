// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace System.Xaml;

/// <summary>Describes a member of a XAML type.</summary>
[SuppressMessage("Style", "SST2301", Justification = "The canonical XAML descriptor is extensible and implements IEquatable<XamlMember>.")]
public partial class XamlMember : IEquatable<XamlMember>
{
    /// <summary>Identifies a directive independently of CLR instance and attached members.</summary>
    private const byte DirectiveKind = 2;

    /// <summary>Stores the name state.</summary>
    private readonly string _name;

    /// <summary>Stores the declaringType state.</summary>
    private readonly XamlType _declaringType;

    /// <summary>Stores the kind state.</summary>
    private readonly byte _kind;

    /// <summary>Stores the initialGetter state.</summary>
    private readonly MethodInfo _initialGetter;

    /// <summary>Stores the initialSetter state.</summary>
    private readonly MethodInfo _initialSetter;

    /// <summary>Stores the underlying state.</summary>
    private Cache<MemberInfo> _underlying;

    /// <summary>Stores the unknown state.</summary>
    private Cache<bool> _unknown;

    /// <summary>Stores the ambient state.</summary>
    private Cache<bool> _ambient;

    /// <summary>Stores the event state.</summary>
    private Cache<bool> _event;

    /// <summary>Stores the readOnly state.</summary>
    private Cache<bool> _readOnly;

    /// <summary>Stores the writeOnly state.</summary>
    private Cache<bool> _writeOnly;

    /// <summary>Stores the readPublic state.</summary>
    private Cache<bool> _readPublic;

    /// <summary>Stores the writePublic state.</summary>
    private Cache<bool> _writePublic;

    /// <summary>Stores the type state.</summary>
    private Cache<XamlType> _type;

    /// <summary>Stores the target state.</summary>
    private Cache<XamlType> _target;

    /// <summary>Stores the invoker state.</summary>
    private Cache<XamlMemberInvoker> _invoker;

    /// <summary>Stores the converter state.</summary>
    private Cache<XamlValueConverter<TypeConverter>> _converter;

    /// <summary>Stores the serializer state.</summary>
    private Cache<XamlValueConverter<ValueSerializer>> _serializer;

    /// <summary>Stores the loader state.</summary>
    private Cache<XamlValueConverter<XamlDeferringLoader>> _loader;

    /// <summary>Stores the depends state.</summary>
    private Cache<IList<XamlMember>> _depends;

    /// <summary>Stores the brackets state.</summary>
    private Cache<IReadOnlyDictionary<char, char>> _brackets;

    /// <summary>Stores the getter state.</summary>
    private Cache<MethodInfo> _getter;

    /// <summary>Stores the setter state.</summary>
    private Cache<MethodInfo> _setter;

    /// <summary>Stores the provider state.</summary>
    private Cache<ICustomAttributeProvider> _provider;

    /// <summary>Stores the visibility state.</summary>
    private Cache<DesignerSerializationVisibility> _visibility;

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="declaringType">The declaringType value.</param>
    /// <param name="isAttachable">The isAttachable value.</param>
    public XamlMember(string name, XamlType declaringType, bool isAttachable)
    {
        _name = name ?? throw new ArgumentNullException(nameof(name));
        _declaringType = declaringType ?? throw new ArgumentNullException(nameof(declaringType));
        _kind = isAttachable ? (byte)1 : (byte)0;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="propertyInfo">The propertyInfo value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    public XamlMember(PropertyInfo propertyInfo, XamlSchemaContext schemaContext)
        : this(propertyInfo, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="propertyInfo">The propertyInfo value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    /// <param name="invoker">The invoker value.</param>
    public XamlMember(PropertyInfo propertyInfo, XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
    {
        ArgumentNullException.ThrowIfNull(propertyInfo);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _name = propertyInfo.Name;
        _declaringType = schemaContext.GetXamlType(propertyInfo.DeclaringType);
        _underlying.Set(propertyInfo);
        _unknown.Set(false);
        _event.Set(false);
        if (invoker is null)
        {
            return;
        }

        _invoker.Set(invoker);
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="eventInfo">The eventInfo value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    public XamlMember(EventInfo eventInfo, XamlSchemaContext schemaContext)
        : this(eventInfo, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="eventInfo">The eventInfo value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    /// <param name="invoker">The invoker value.</param>
    public XamlMember(EventInfo eventInfo, XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
    {
        ArgumentNullException.ThrowIfNull(eventInfo);
        ArgumentNullException.ThrowIfNull(schemaContext);
        _name = eventInfo.Name;
        _declaringType = schemaContext.GetXamlType(eventInfo.DeclaringType);
        _underlying.Set(eventInfo);
        _unknown.Set(false);
        _event.Set(true);
        if (invoker is null)
        {
            return;
        }

        _invoker.Set(invoker);
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="attachablePropertyName">The attachablePropertyName value.</param>
    /// <param name="getter">The getter value.</param>
    /// <param name="setter">The setter value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    public XamlMember(string attachablePropertyName, MethodInfo getter, MethodInfo setter, XamlSchemaContext schemaContext)
        : this(attachablePropertyName, getter, setter, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="attachablePropertyName">The attachablePropertyName value.</param>
    /// <param name="getter">The getter value.</param>
    /// <param name="setter">The setter value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    /// <param name="invoker">The invoker value.</param>
    public XamlMember(string attachablePropertyName, MethodInfo getter, MethodInfo setter, XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);
        MethodInfo accessor = getter ?? setter ?? throw new ArgumentNullException(null, "A getter or setter is required.");
        _name = attachablePropertyName ?? throw new ArgumentNullException(nameof(attachablePropertyName));
        if (getter is not null && (getter.GetParameters().Length != 1 || getter.ReturnType == typeof(void)))
        {
            throw new ArgumentException("An attached getter requires one parameter and a return value.", nameof(getter));
        }

        ValidateSetter(setter, nameof(setter));
        _declaringType = schemaContext.GetXamlType(accessor.DeclaringType);
        _kind = 1;
        _initialGetter = getter;
        _initialSetter = setter;
        _getter.Set(getter);
        _setter.Set(setter);
        _underlying.Set(accessor);
        _unknown.Set(false);
        _event.Set(false);
        if (invoker is null)
        {
            return;
        }

        _invoker.Set(invoker);
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="attachableEventName">The attachableEventName value.</param>
    /// <param name="adder">The adder value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    public XamlMember(string attachableEventName, MethodInfo adder, XamlSchemaContext schemaContext)
        : this(attachableEventName, adder, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="attachableEventName">The attachableEventName value.</param>
    /// <param name="adder">The adder value.</param>
    /// <param name="schemaContext">The schemaContext value.</param>
    /// <param name="invoker">The invoker value.</param>
    public XamlMember(string attachableEventName, MethodInfo adder, XamlSchemaContext schemaContext, XamlMemberInvoker invoker)
    {
        ArgumentNullException.ThrowIfNull(adder);
        ArgumentNullException.ThrowIfNull(schemaContext);
        ValidateSetter(adder, nameof(adder));
        _name = attachableEventName ?? throw new ArgumentNullException(nameof(attachableEventName));
        _declaringType = schemaContext.GetXamlType(adder.DeclaringType);
        _kind = 1;
        _initialSetter = adder;
        _getter.Set(null);
        _setter.Set(adder);
        _underlying.Set(adder);
        _unknown.Set(false);
        _event.Set(true);
        if (invoker is null)
        {
            return;
        }

        _invoker.Set(invoker);
    }

    /// <summary>Initializes a new instance of the <see cref="XamlMember"/> class.</summary>
    /// <param name="name">The name value.</param>
    /// <param name="type">The type value.</param>
    /// <param name="converter">The converter value.</param>
    /// <param name="unknown">The unknown value.</param>
    internal XamlMember(string name, XamlType type, XamlValueConverter<TypeConverter> converter, bool unknown)
    {
        _name = name;
        _kind = DirectiveKind;
        _unknown.Set(unknown);
        _type.Set(type);
        _converter.Set(converter);
        _serializer.Set(null);
        _loader.Set(null);
        _brackets.Set(null);
    }

    /// <summary>Gets the type declaring this member.</summary>
    public XamlType DeclaringType => _declaringType;

    /// <summary>Gets the member name.</summary>
    public string Name => _name;

    /// <summary>Gets whether the name conforms to XAML naming rules.</summary>
    public bool IsNameValid => IsValidName(_name);

    /// <summary>Gets whether CLR metadata for this member is unavailable.</summary>
    public bool IsUnknown => _unknown.Get(LookupIsUnknown);

    /// <summary>Gets whether the member is attached.</summary>
    public bool IsAttachable => _kind == 1;

    /// <summary>Gets whether the member is a directive.</summary>
    public bool IsDirective => _kind == DirectiveKind;

    /// <summary>Gets whether the member is an event.</summary>
    public bool IsEvent => !IsUnknown && _event.Get(LookupIsEvent);

    /// <summary>Gets whether the member participates in ambient lookup.</summary>
    public bool IsAmbient => !IsUnknown && _ambient.Get(LookupIsAmbient);

    /// <summary>Gets whether the member lacks a setter.</summary>
    public bool IsReadOnly => !IsUnknown && _readOnly.Get(LookupIsReadOnly);

    /// <summary>Gets whether the member lacks a getter.</summary>
    public bool IsWriteOnly => !IsUnknown && _writeOnly.Get(LookupIsWriteOnly);

    /// <summary>Gets whether the member can be read publicly.</summary>
    public bool IsReadPublic => (IsUnknown || _readPublic.Get(LookupIsReadPublic)) && _declaringType?.IsPublic != false;

    /// <summary>Gets whether the member can be written publicly.</summary>
    public bool IsWritePublic => (IsUnknown || _writePublic.Get(LookupIsWritePublic)) && _declaringType?.IsPublic != false;

    /// <summary>Gets the member's value type.</summary>
    public XamlType Type => _type.Get(() => IsUnknown ? XamlLanguage.Object : LookupType() ?? XamlLanguage.Object);

    /// <summary>Gets the target type accepted by an attached member.</summary>
    public XamlType TargetType => !IsAttachable ? _declaringType : _target.Get(() => IsUnknown ? XamlLanguage.Object : LookupTargetType() ?? XamlLanguage.Object);

    /// <summary>Gets the invoker used to access values.</summary>
    public XamlMemberInvoker Invoker => _invoker.Get(() => IsUnknown ? XamlMemberInvoker.UnknownInvoker : LookupInvoker() ?? XamlMemberInvoker.UnknownInvoker);

    /// <summary>Gets the underlying CLR member.</summary>
    public MemberInfo UnderlyingMember => _underlying.Get(LookupUnderlyingMember);

    /// <summary>Gets the value converter.</summary>
    public XamlValueConverter<TypeConverter> TypeConverter => _converter.Get(() => IsUnknown ? null : LookupTypeConverter());

    /// <summary>Gets the value serializer.</summary>
    public XamlValueConverter<ValueSerializer> ValueSerializer => _serializer.Get(() => IsUnknown ? null : LookupValueSerializer());

    /// <summary>Gets the deferred content loader.</summary>
    public XamlValueConverter<XamlDeferringLoader> DeferringLoader => _loader.Get(() => IsUnknown ? null : LookupDeferringLoader());

    /// <summary>Gets the members that should be assigned before this member.</summary>
    public IList<XamlMember> DependsOn => _depends.Get(() => IsUnknown ? Array.AsReadOnly(Array.Empty<XamlMember>()) : LookupDependsOn() ?? Array.AsReadOnly(Array.Empty<XamlMember>()));

    /// <summary>Gets the bracket pairs used for markup extension arguments.</summary>
    public IReadOnlyDictionary<char, char> MarkupExtensionBracketCharacters => _brackets.Get(() => IsUnknown ? null : LookupMarkupExtensionBracketCharacters());

    /// <summary>Gets the designer serialization visibility.</summary>
    public DesignerSerializationVisibility SerializationVisibility => _visibility.Get(() => IsUnknown ? DesignerSerializationVisibility.Visible : GetSerializationVisibility());

    /// <summary>Gets the preferred namespace for this member.</summary>
    public string PreferredXamlNamespace
    {
        get
        {
            IList<string> namespaces = GetXamlNamespaces();
            return namespaces.Count == 0 ? null : namespaces[0];
        }
    }

    /// <summary>Gets the Getter value.</summary>
    internal MethodInfo Getter => _getter.Get(() => IsUnknown ? null : LookupUnderlyingGetter());

    /// <summary>Gets the Setter value.</summary>
    internal MethodInfo Setter => _setter.Get(() => IsUnknown ? null : LookupUnderlyingSetter());

    /// <summary>Tests whether two member descriptors identify the same member.</summary>
    /// <param name="xamlMember1">The xamlMember1 value.</param>
    /// <param name="xamlMember2">The xamlMember2 value.</param>
    /// <returns>Whether the descriptors satisfy the comparison.</returns>
    [SuppressMessage("Style", "SST2464", Justification = "Canonical member equality uses the immutable name, member kind and declaring type identity.")]
    public static bool operator ==(XamlMember xamlMember1, XamlMember xamlMember2)
    {
        if (ReferenceEquals(xamlMember1, xamlMember2))
        {
            return true;
        }

        if (xamlMember1 is null || xamlMember2 is null)
        {
            return false;
        }

        if (xamlMember1._kind != xamlMember2._kind || xamlMember1.Name != xamlMember2.Name)
        {
            return false;
        }

        return xamlMember1.IsDirective
            ? XamlDirective.NamespacesAreEqual((XamlDirective)xamlMember1, (XamlDirective)xamlMember2)
            : xamlMember1.DeclaringType == xamlMember2.DeclaringType && xamlMember1.IsUnknown == xamlMember2.IsUnknown;
    }

    /// <summary>Tests whether two member descriptors differ.</summary>
    /// <param name="xamlMember1">The xamlMember1 value.</param>
    /// <param name="xamlMember2">The xamlMember2 value.</param>
    /// <returns>Whether the descriptors satisfy the comparison.</returns>
    public static bool operator !=(XamlMember xamlMember1, XamlMember xamlMember2) => (xamlMember1 == xamlMember2) is false;

    /// <summary>Gets the XAML namespaces associated with the member.</summary>
    /// <returns>The lookup result.</returns>
    public virtual IList<string> GetXamlNamespaces() => DeclaringType.GetXamlNamespaces();

    /// <inheritdoc/>
    public override string ToString() => $"{_declaringType}.{Name}";

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is XamlMember other && this == other;

    /// <summary>Compares two member descriptors.</summary>
    /// <param name="other">The other value.</param>
    /// <returns>The lookup result.</returns>
    public bool Equals(XamlMember other) => this == other;

    /// <inheritdoc/>
    public override int GetHashCode() => Name.GetHashCode(StringComparison.Ordinal) ^ _kind ^ DeclaringType.GetHashCode();

    /// <summary>Looks up the invoker for this member.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual XamlMemberInvoker LookupInvoker() => UnderlyingMember is null ? null : new XamlMemberInvoker(this);

    /// <summary>Looks up an alternative attribute provider.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual ICustomAttributeProvider LookupCustomAttributeProvider() => null;

    /// <summary>Looks up whether the member is ambient.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsAmbient() => HasAttribute(typeof(AmbientAttribute));

    /// <summary>Looks up whether this member is an event.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsEvent() => UnderlyingMember is EventInfo;

    /// <summary>Looks up whether reading the member is public.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsReadPublic() => Getter?.IsPublic != false && !IsWriteOnly;

    /// <summary>Looks up whether writing the member is public.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsWritePublic() => Setter?.IsPublic != false && !IsReadOnly;

    /// <summary>Looks up whether the member lacks a setter.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsReadOnly() => UnderlyingMember is not null && Setter is null;

    /// <summary>Looks up whether the member lacks a getter.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsWriteOnly() => UnderlyingMember is not null && Getter is null;

    /// <summary>Looks up whether the member has no CLR metadata.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual bool LookupIsUnknown() => UnderlyingMember is null;

    /// <summary>Looks up the target type for an attached member.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual XamlType LookupTargetType()
    {
        if (!IsAttachable)
        {
            return _declaringType;
        }

        return UnderlyingMember is MethodInfo method && method.GetParameters().Length > 0 ? Context.GetXamlType(method.GetParameters()[0].ParameterType) : XamlLanguage.Object;
    }

    /// <summary>Looks up the CLR member.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual MemberInfo LookupUnderlyingMember() => _underlying.Value;

    /// <summary>Looks up the getter.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual MethodInfo LookupUnderlyingGetter() => _initialGetter ?? (UnderlyingMember as PropertyInfo)?.GetGetMethod(true);

    /// <summary>Looks up the setter or event adder.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual MethodInfo LookupUnderlyingSetter() => _initialSetter ??
        (UnderlyingMember is PropertyInfo property ? property.GetSetMethod(true) : (UnderlyingMember as EventInfo)?.GetAddMethod(true));

    /// <summary>Looks up the value type.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual XamlType LookupType()
    {
        Type type = UnderlyingMember switch
        {
            PropertyInfo property => property.PropertyType,
            EventInfo @event => @event.EventHandlerType,
            MethodInfo method when method.ReturnType is not null && method.ReturnType != typeof(void) => method.ReturnType,
            MethodInfo method when method.GetParameters().Length == 2 => method.GetParameters()[1].ParameterType,
            _ => null,
        };
        return type is null ? null : Context.GetXamlType(type);
    }

    /// <summary>Looks up the value converter.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        Type converter = GetAttributeType(typeof(TypeConverterAttribute));
        return converter is null ? Type.TypeConverter : Context.GetValueConverter<TypeConverter>(converter, null);
    }

    /// <summary>Looks up the value serializer.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual XamlValueConverter<ValueSerializer> LookupValueSerializer()
    {
        Type serializer = GetAttributeType(typeof(ValueSerializerAttribute));
        return serializer is null ? Type.ValueSerializer : Context.GetValueConverter<ValueSerializer>(serializer, null);
    }

    /// <summary>Looks up the deferred content loader.</summary>
    /// <returns>The lookup result.</returns>
    protected virtual XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
    {
        List<object> values = GetAttributeValues(typeof(XamlDeferLoadAttribute));
        return values.Count == 0
            ? Type.DeferringLoader
            : Context.GetValueConverter<XamlDeferringLoader>(ReadAttributeType(values[0], typeof(XamlDeferLoadAttribute)), null);
    }

    /// <summary>Looks up the dependencies of this member.</summary>
    /// <returns>The lookup result.</returns>
    [SuppressMessage("Style", "SST2306", Justification = "The canonical protected lookup returns null when no dependencies exist; the public property supplies an empty list.")]
    protected virtual IList<XamlMember> LookupDependsOn()
    {
        var result = new List<XamlMember>();
        foreach (object value in GetAttributeValues(typeof(DependsOnAttribute)))
        {
            string name=value is DependsOnAttribute attribute ? attribute.Name : (string)((CustomAttributeData)value).ConstructorArguments[0].Value;
            XamlMember member = _declaringType.GetMember(name);
            if (member is not null)
            {
                result.Add(member);
            }
        }

        return result.Count == 0 ? null : result.AsReadOnly();
    }

    /// <summary>Looks up the markup extension bracket pairs.</summary>
    /// <returns>The lookup result.</returns>
    [SuppressMessage("Style", "SST2306", Justification = "Canonical lookups return null when no attribute provider exists or a custom provider supplies no bracket pairs.")]
    protected virtual IReadOnlyDictionary<char, char> LookupMarkupExtensionBracketCharacters()
    {
        var result = new Dictionary<char, char>();
        foreach (object value in GetAttributeValues(typeof(MarkupExtensionBracketCharactersAttribute)))
        {
            if (value is MarkupExtensionBracketCharactersAttribute attribute)
            {
                result.Add(attribute.OpeningBracket, attribute.ClosingBracket);
            }
            else
            {
                var data = (CustomAttributeData)value;
                result.Add((char)data.ConstructorArguments[0].Value, (char)data.ConstructorArguments[1].Value);
            }
        }

        return result.Count == 0 && AttributeProvider is not MemberInfo ? null : new ReadOnlyDictionary<char, char>(result);
    }
}
