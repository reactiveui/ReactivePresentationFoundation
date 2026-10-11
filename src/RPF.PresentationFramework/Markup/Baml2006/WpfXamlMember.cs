// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.

#nullable disable annotations

using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;
using System.Xaml;
using System.Xaml.Schema;

namespace System.Windows.Baml2006;

/// <summary>Represents a WPF dependency property or routed event in a XAML schema.</summary>
internal class WpfXamlMember : XamlMember, System.Windows.Markup.IProvideValueTarget
{
    /// <summary>Whether legacy XAML rules are active for this member.</summary>
    private readonly bool _useV3RulesValue;

    /// <summary>The cached content-property member with legacy getter fallback.</summary>
    private WpfXamlMember _asContentProperty;

    /// <summary>Whether the reflected underlying member has already been resolved.</summary>
    private bool _underlyingMemberIsKnownValue;

    /// <summary>Initializes a new instance of the <see cref="WpfXamlMember"/> class for a dependency property and its CLR property.</summary>
    /// <param name="dependencyProperty">The dependency property represented by the member.</param>
    /// <param name="property">The CLR property associated with the dependency property.</param>
    /// <param name="schemaContext">The schema context that owns this member.</param>
    /// <param name="useV3Rules">Whether to preserve the legacy XAML rules.</param>
    public WpfXamlMember(DependencyProperty dependencyProperty, PropertyInfo property, XamlSchemaContext schemaContext, bool useV3Rules)
        : base(property, schemaContext)
    {
        DependencyProperty = dependencyProperty;
        _useV3RulesValue = useV3Rules;
        _underlyingMemberIsKnownValue = true;
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlMember"/> class for an attachable dependency property.</summary>
    /// <param name="dependencyProperty">The dependency property represented by the member.</param>
    /// <param name="getter">The CLR getter for the attached property.</param>
    /// <param name="setter">The CLR setter for the attached property.</param>
    /// <param name="schemaContext">The schema context that owns this member.</param>
    /// <param name="useV3Rules">Whether to preserve the legacy XAML rules.</param>
    public WpfXamlMember(DependencyProperty dependencyProperty, MethodInfo getter, MethodInfo setter, XamlSchemaContext schemaContext, bool useV3Rules)
        : base(dependencyProperty.Name, getter, setter, schemaContext)
    {
        DependencyProperty = dependencyProperty;
        _useV3RulesValue = useV3Rules;
        _underlyingMemberIsKnownValue = true;
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlMember"/> class for a routed event and its CLR event.</summary>
    /// <param name="routedEvent">The routed event represented by the member.</param>
    /// <param name="eventInfo">The CLR event associated with the routed event.</param>
    /// <param name="schemaContext">The schema context that owns this member.</param>
    /// <param name="useV3Rules">Whether to preserve the legacy XAML rules.</param>
    public WpfXamlMember(RoutedEvent routedEvent, EventInfo eventInfo, XamlSchemaContext schemaContext, bool useV3Rules)
        : base(eventInfo, schemaContext)
    {
        RoutedEvent = routedEvent;
        _useV3RulesValue = useV3Rules;
        _underlyingMemberIsKnownValue = true;
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlMember"/> class for an attachable routed event.</summary>
    /// <param name="routedEvent">The routed event represented by the member.</param>
    /// <param name="setter">The CLR setter for the attached event.</param>
    /// <param name="schemaContext">The schema context that owns this member.</param>
    /// <param name="useV3Rules">Whether to preserve the legacy XAML rules.</param>
    public WpfXamlMember(RoutedEvent routedEvent, MethodInfo setter, XamlSchemaContext schemaContext, bool useV3Rules)
        : base(routedEvent.Name, setter, schemaContext)
    {
        RoutedEvent = routedEvent;
        _useV3RulesValue = useV3Rules;
        _underlyingMemberIsKnownValue = true;
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlMember"/> class for a schema-resolved dependency property.</summary>
    /// <param name="dependencyProperty">The dependency property represented by the member.</param>
    /// <param name="isAttachable">Whether the member is attached.</param>
    /// <param name="schemaContext">The schema context that owns this member.</param>
    /// <param name="useV3Rules">Whether to preserve the legacy XAML rules.</param>
    internal WpfXamlMember(DependencyProperty dependencyProperty, bool isAttachable, XamlSchemaContext schemaContext, bool useV3Rules)
        : base(dependencyProperty.Name, schemaContext.GetXamlType(dependencyProperty.OwnerType), isAttachable)
    {
        DependencyProperty = dependencyProperty;
        _useV3RulesValue = useV3Rules;
    }

    /// <summary>Initializes a new instance of the <see cref="WpfXamlMember"/> class for a schema-resolved routed event.</summary>
    /// <param name="routedEvent">The routed event represented by the member.</param>
    /// <param name="isAttachable">Whether the member is attached.</param>
    /// <param name="schemaContext">The schema context that owns this member.</param>
    /// <param name="useV3Rules">Whether to preserve the legacy XAML rules.</param>
    internal WpfXamlMember(RoutedEvent routedEvent, bool isAttachable, XamlSchemaContext schemaContext, bool useV3Rules)
        : base(routedEvent.Name, schemaContext.GetXamlType(routedEvent.OwnerType), isAttachable)
    {
        RoutedEvent = routedEvent;
        _useV3RulesValue = useV3Rules;
    }

    /// <summary>Gets or sets the dependency property represented by this member.</summary>
    public DependencyProperty DependencyProperty { get; set; }

    /// <summary>Gets or sets the routed event represented by this member.</summary>
    public RoutedEvent RoutedEvent { get; set; }

    /// <summary>Gets the member variant that applies the legacy content-property getter fallback.</summary>
    internal WpfXamlMember AsContentProperty => _asContentProperty ??= GetAsContentProperty();

    /// <summary>Gets whether the content-property getter fallback is enabled.</summary>
    internal bool ApplyGetterFallback { get; private set; }

    /// <summary>Gets the target object for the provide-value-target service.</summary>
    object System.Windows.Markup.IProvideValueTarget.TargetObject => throw new NotSupportedException();

    /// <summary>Gets the dependency property or reflected member targeted by this member.</summary>
    object System.Windows.Markup.IProvideValueTarget.TargetProperty => (object)DependencyProperty ?? UnderlyingMember;

    /// <summary>Gets the base-type member matching this member's name and attachment mode.</summary>
    private XamlMember BaseUnderlyingMember
    {
        get
        {
            if (field is null && DeclaringType is WpfXamlType wpfType)
            {
                field = wpfType.FindBaseXamlMember(Name, IsAttachable);
                field ??= wpfType.FindBaseXamlMember(Name, !IsAttachable);
            }

            return field;
        }
    }

    /// <summary>Looks up the member's schema type using its originating schema context.</summary>
    /// <returns>The XAML type for the dependency property or routed-event handler.</returns>
    protected override XamlType LookupType()
    {
        if (DependencyProperty is not null)
        {
            return DeclaringType.SchemaContext.GetXamlType(DependencyProperty.PropertyType);
        }

        return RoutedEvent is not null ? DeclaringType.SchemaContext.GetXamlType(RoutedEvent.HandlerType) : base.LookupType();
    }

    /// <summary>Supplies the canonical line-height converter without reflective converter construction.</summary>
    /// <returns>The canonical line-height converter or the ordinary member converter.</returns>
    protected override XamlValueConverter<TypeConverter> LookupTypeConverter()
    {
        if (HasCanonicalCommandDeclaration())
        {
            return new WpfRuntimeFactoryConverter(typeof(CommandConverter), null, null, static () => new CommandConverter());
        }

        var converter = base.LookupTypeConverter();
        if (converter?.ConverterType == typeof(CommandConverter))
        {
            return new WpfRuntimeFactoryConverter(converter.ConverterType, converter.TargetType, converter.Name, static () => new CommandConverter());
        }

        if (!HasCanonicalLineHeightDeclaration())
        {
            return converter;
        }

        if (converter?.ConverterType == typeof(LengthConverter))
        {
            return new WpfRuntimeFactoryConverter(converter.ConverterType, converter.TargetType, converter.Name, static () => new LengthConverter());
        }

        return converter?.ConverterType == typeof(DoubleConverter)
            ? new WpfRuntimeFactoryConverter(typeof(LengthConverter), null, null, static () => new LengthConverter())
            : converter;
    }

    /// <summary>Looks up the CLR member and falls back to the matching base type member.</summary>
    /// <returns>The reflected member, if one can be found.</returns>
    protected override MemberInfo LookupUnderlyingMember()
    {
        var member = base.LookupUnderlyingMember() ?? BaseUnderlyingMember?.UnderlyingMember;
        _underlyingMemberIsKnownValue = true;
        return member;
    }

    /// <summary>Looks up the CLR setter and falls back to the matching base type member.</summary>
    /// <returns>The reflected setter, if one can be found.</returns>
    protected override MethodInfo LookupUnderlyingSetter()
    {
        var setter = base.LookupUnderlyingSetter() ?? BaseUnderlyingMember?.Invoker.UnderlyingSetter;
        _underlyingMemberIsKnownValue = true;
        return setter;
    }

    /// <summary>Looks up the CLR getter and falls back to the matching base type member.</summary>
    /// <returns>The reflected getter, if one can be found.</returns>
    protected override MethodInfo LookupUnderlyingGetter()
    {
        var getter = base.LookupUnderlyingGetter() ?? BaseUnderlyingMember?.Invoker.UnderlyingGetter;
        _underlyingMemberIsKnownValue = true;
        return getter;
    }

    /// <summary>Gets whether the dependency property is read-only.</summary>
    /// <returns><see langword="true"/> when the dependency property is read-only.</returns>
    protected override bool LookupIsReadOnly() => DependencyProperty?.ReadOnly ?? base.LookupIsReadOnly();

    /// <summary>Gets whether this member represents a routed event.</summary>
    /// <returns><see langword="true"/> when this member represents a routed event.</returns>
    protected override bool LookupIsEvent() => RoutedEvent is not null;

    /// <summary>Creates the WPF-specific invoker for this member.</summary>
    /// <returns>The WPF-specific member invoker.</returns>
    protected override XamlMemberInvoker LookupInvoker() => new WpfMemberInvoker(this);

    /// <summary>Reports that this WPF member has a known schema description.</summary>
    /// <returns><see langword="false"/> because WPF members are known.</returns>
    protected override bool LookupIsUnknown() => false;

    /// <summary>Looks up the deferring loader unless legacy rules disable it.</summary>
    /// <returns>The deferring loader converter, if present.</returns>
    protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()
        => _useV3RulesValue ? null : base.LookupDeferringLoader();

    /// <summary>Creates the content-property member with its legacy getter fallback when needed.</summary>
    /// <returns>This member or a fallback-enabled member.</returns>
    protected virtual WpfXamlMember GetAsContentProperty()
    {
        if (DependencyProperty is null)
        {
            return this;
        }

        var result = GetContentPropertyMember();
        if (result is null)
        {
            return this;
        }

        result.ApplyGetterFallback = true;
        return result;
    }

    /// <summary>Creates the matching content-property member when a CLR getter fallback is possible.</summary>
    /// <returns>The member to use for content access, or <see langword="null"/> when no fallback applies.</returns>
    private WpfXamlMember GetContentPropertyMember()
    {
        if (!_underlyingMemberIsKnownValue)
        {
            return CreateContentPropertyMember();
        }

        var property = UnderlyingMember as PropertyInfo;
        return property is null ? null : CreateContentPropertyMember(property);
    }

    /// <summary>Creates a schema-resolved content-property member.</summary>
    /// <returns>The member to use for content access.</returns>
    private WpfXamlMember CreateContentPropertyMember()
        => new(DependencyProperty, false, DeclaringType.SchemaContext, _useV3RulesValue);

    /// <summary>Creates a content-property member from its reflected CLR property.</summary>
    /// <param name="property">The reflected CLR property.</param>
    /// <returns>The member to use for content access.</returns>
    private WpfXamlMember CreateContentPropertyMember(PropertyInfo property)
        => new(DependencyProperty, property, DeclaringType.SchemaContext, _useV3RulesValue);

    /// <summary>Identifies the framework command property without matching a hidden custom member.</summary>
    /// <returns>Whether this is the canonical input-binding declaration.</returns>
    private bool HasCanonicalCommandDeclaration() =>
        DependencyProperty == InputBinding.CommandProperty && UnderlyingMember?.DeclaringType == typeof(InputBinding);

    /// <summary>Checks exact canonical member identity before restoring metadata removed by trimming.</summary>
    /// <returns>Whether this is a framework line-height declaration rather than a custom hidden member.</returns>
    private bool HasCanonicalLineHeightDeclaration()
    {
        if (Name != nameof(Block.LineHeight) || DependencyProperty != Block.LineHeightProperty)
        {
            return false;
        }

        Type declaringType = UnderlyingMember?.DeclaringType ?? DeclaringType.UnderlyingType;
        return declaringType == typeof(Block) || declaringType == typeof(TextBlock) || declaringType == typeof(FlowDocument);
    }
}
