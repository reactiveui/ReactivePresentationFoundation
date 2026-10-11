// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native framework language API, metadata and ordinary property access.</summary>
public sealed class FrameworkLanguageApiParityTests
{
    /// <summary>The native CLR language property name.</summary>
    private const string LanguagePropertyName = nameof(FrameworkElement.Language);

    /// <summary>The default language tag.</summary>
    private const string DefaultLanguageTag = "en-US";

    /// <summary>Both owners match the native public member shape, XML language declaration and effective oblivious nullability.</summary>
    /// <param name="owner">The framework type declaring the contract.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(FrameworkElement))]
    [Arguments(typeof(FrameworkContentElement))]
    public async Task DeclaredPublicMemberShapeAndEffectiveNullabilityMatchNative(Type owner)
    {
        var property = owner.GetProperty(LanguagePropertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = owner.GetField("LanguageProperty", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var getter = property.GetMethod ?? throw new InvalidOperationException("The language property must have a getter.");
        var setter = property.SetMethod ?? throw new InvalidOperationException("The language property must have a setter.");
        var languageAttribute = owner.GetCustomAttribute<XmlLangPropertyAttribute>(inherit: false);
        var initializationAttribute = owner.GetCustomAttribute<UsableDuringInitializationAttribute>(inherit: false);
        var nullability = new NullabilityInfoContext();
        var propertyNullability = nullability.Create(property);
        await Assert.That(property.DeclaringType).IsEqualTo(owner);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(XmlLanguage));
        await Assert.That(property.Attributes).IsEqualTo(PropertyAttributes.None);
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(property.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(property.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(field.DeclaringType).IsEqualTo(owner);
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(field.Attributes).IsEqualTo(FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.InitOnly);
        await Assert.That(field.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(field.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(languageAttribute!.Name).IsEqualTo(LanguagePropertyName);
        await Assert.That(initializationAttribute!.Usable).IsTrue();
        await Assert.That(owner.GetCustomAttributes(typeof(XmlLangPropertyAttribute), inherit: false).Length).IsEqualTo(1);
        await Assert.That(propertyNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(propertyNullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(field).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(field).WriteState).IsEqualTo(NullabilityState.Unknown);
        await VerifyLanguageAccessor(getter, typeof(XmlLanguage), 0);
        await VerifyLanguageAccessor(setter, typeof(void), 1);
        await VerifyLanguageValueParameter(setter.GetParameters()[0]);
        await Assert.That(nullability.Create(getter.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.Create(getter.ReturnParameter).WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Both owners match native absence of raw compiler nullable metadata on their types and language members.</summary>
    /// <param name="owner">The framework type declaring the contract.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(FrameworkElement))]
    [Arguments(typeof(FrameworkContentElement))]
    public async Task OwnersAndLanguageMembersHaveNoRawNullableAttributes(Type owner)
    {
        var property = owner.GetProperty(LanguagePropertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = owner.GetField("LanguageProperty", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        var getter = property.GetMethod ?? throw new InvalidOperationException("The language property must have a getter.");
        var setter = property.SetMethod ?? throw new InvalidOperationException("The language property must have a setter.");
        await Assert.That(HasNullableAttributes(owner.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(property.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(field.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(getter.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(setter.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(getter.ReturnParameter.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(setter.ReturnParameter.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(setter.GetParameters()[0].GetCustomAttributesData())).IsFalse();
    }

    /// <summary>Generated lifetime events retain the native oblivious handler contract.</summary>
    /// <param name="eventName">The declared framework event.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(nameof(FrameworkElement.Loaded))]
    [Arguments(nameof(FrameworkElement.Unloaded))]
    public async Task GeneratedLifetimeEventsHaveNativeEffectiveNullability(string eventName)
    {
        var lifetimeEvent = typeof(FrameworkElement).GetEvent(eventName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var nullability = new NullabilityInfoContext();
        var eventNullability = nullability.Create(lifetimeEvent);
        await Assert.That(lifetimeEvent.EventHandlerType).IsEqualTo(typeof(RoutedEventHandler));
        await Assert.That(eventNullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(eventNullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>The content owner retains the same writable dependency-property identity and native metadata.</summary>
    /// <param name="owner">The type whose metadata is observed.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(FrameworkElement))]
    [Arguments(typeof(FrameworkContentElement))]
    [Arguments(typeof(Border))]
    [Arguments(typeof(System.Windows.Documents.Run))]
    public async Task SharedIdentityAndMetadataMatchNative(Type owner)
    {
        var property = FrameworkElement.LanguageProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(owner);
        await Assert.That(FrameworkContentElement.LanguageProperty).IsSameReferenceAs(property);
        await Assert.That(property.OwnerType).IsEqualTo(typeof(FrameworkElement));
        await Assert.That(property.Name).IsEqualTo(LanguagePropertyName);
        await Assert.That(property.PropertyType).IsEqualTo(typeof(XmlLanguage));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(property.ValidateValueCallback).IsNull();
        await Assert.That(metadata.DefaultValue).IsSameReferenceAs(XmlLanguage.GetLanguage(DefaultLanguageTag));
        await Assert.That(metadata.Inherits && metadata.AffectsMeasure).IsTrue();
        await Assert.That(HasUnexpectedMetadataFlags(metadata)).IsFalse();
        await Assert.That(metadata.IsDataBindingAllowed).IsTrue();
        await Assert.That(metadata.DefaultUpdateSourceTrigger).IsEqualTo(UpdateSourceTrigger.PropertyChanged);
        await Assert.That(metadata.PropertyChangedCallback).IsNull();
        await Assert.That(metadata.CoerceValueCallback).IsNull();
    }

    /// <summary>Native wrappers share raw local values, accept null and restore the default after clearing.</summary>
    /// <param name="content">Whether to observe a nonvisual owner.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WrapperAndPropertyStorageRoundTrip(bool content)
    {
        var target = CreateOwner(content);
        var property = FrameworkElement.LanguageProperty;
        var initial = ReadLanguage(target);
        var initialLocal = target.ReadLocalValue(property);
        var french = XmlLanguage.GetLanguage("fr-FR");
        WriteLanguage(target, french);
        var wrapperLocal = target.ReadLocalValue(property);
        var wrapperEffective = target.GetValue(property);
        var german = XmlLanguage.GetLanguage("de-DE");
        target.SetValue(property, german);
        var rawEffective = ReadLanguage(target);
        WriteLanguage(target, null!);
        var nullEffective = ReadLanguage(target);
        var nullLocal = target.ReadLocalValue(property);
        target.SetValue(property, french);
        target.SetValue(property, null);
        var rawNull = ReadLanguage(target);
        target.ClearValue(property);
        var cleared = ReadLanguage(target);
        var clearedLocal = target.ReadLocalValue(property);
        await Assert.That(initial).IsSameReferenceAs(XmlLanguage.GetLanguage(DefaultLanguageTag));
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(wrapperLocal).IsSameReferenceAs(french);
        await Assert.That(wrapperEffective).IsSameReferenceAs(french);
        await Assert.That(rawEffective).IsSameReferenceAs(german);
        await Assert.That(nullEffective).IsNull();
        await Assert.That(nullLocal).IsNull();
        await Assert.That(rawNull).IsNull();
        await Assert.That(cleared).IsSameReferenceAs(initial);
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Raw dependency-property access rejects a string without replacing the preceding language.</summary>
    /// <param name="content">Whether to observe a nonvisual owner.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidRawValueDoesNotReplaceLanguage(bool content)
    {
        var target = CreateOwner(content);
        var language = XmlLanguage.GetLanguage("it-IT");
        WriteLanguage(target, language);
        await Assert.That(() => target.SetValue(FrameworkElement.LanguageProperty, "it-IT")).Throws<ArgumentException>();
        await Assert.That(ReadLanguage(target)).IsSameReferenceAs(language);
        await Assert.That(target.ReadLocalValue(FrameworkElement.LanguageProperty)).IsSameReferenceAs(language);
    }

    /// <summary>The attached registration works on a dependency object outside either framework owner hierarchy.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AttachedPropertySupportsOrdinaryDependencyObjects()
    {
        var target = new DependencyObject();
        var property = FrameworkElement.LanguageProperty;
        var initial = target.GetValue(property);
        var language = XmlLanguage.GetLanguage("ja-JP");
        target.SetValue(property, language);
        var assigned = target.GetValue(property);
        target.ClearValue(property);
        await Assert.That(initial).IsSameReferenceAs(XmlLanguage.GetLanguage(DefaultLanguageTag));
        await Assert.That(assigned).IsSameReferenceAs(language);
        await Assert.That(target.GetValue(property)).IsSameReferenceAs(initial);
    }

    /// <summary>The designer property converter supplies a language object usable by either CLR wrapper.</summary>
    /// <param name="content">Whether to observe a nonvisual owner.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyConverterRoundTripsLanguageTag(bool content)
    {
        var target = CreateOwner(content);
        var descriptor = TypeDescriptor.GetProperties(target)[LanguagePropertyName]!;
        var converter = descriptor.Converter;
        var converted = (XmlLanguage)converter.ConvertFromInvariantString("FR-ca")!;
        descriptor.SetValue(target, converted);
        var effective = ReadLanguage(target);
        var convertedBack = converter.ConvertToInvariantString(effective);
        await Assert.That(descriptor.PropertyType).IsEqualTo(typeof(XmlLanguage));
        await Assert.That(converter).IsTypeOf<XmlLanguageConverter>();
        await Assert.That(effective).IsSameReferenceAs(XmlLanguage.GetLanguage("fr-CA"));
        await Assert.That(convertedBack).IsEqualTo("fr-ca");
    }

    /// <summary>Creates a real framework owner for the two common property-access contracts.</summary>
    /// <param name="content">Whether a nonvisual owner is required.</param>
    /// <returns>The owner.</returns>
    private static DependencyObject CreateOwner(bool content) => content ? new FrameworkContentElement() : new FrameworkElement();

    /// <summary>Checks that no unrelated metadata flags were added to the native language property.</summary>
    /// <param name="metadata">The metadata to inspect.</param>
    /// <returns>Whether any unexpected flag is set.</returns>
    private static bool HasUnexpectedMetadataFlags(FrameworkPropertyMetadata metadata) =>
        metadata.AffectsArrange || metadata.AffectsRender || metadata.AffectsParentMeasure
        || metadata.AffectsParentArrange || metadata.OverridesInheritanceBehavior || metadata.IsNotDataBindable
        || metadata.BindsTwoWayByDefault || metadata.Journal || metadata.SubPropertiesDoNotAffectRender
        || metadata.IsAnimationProhibited;

    /// <summary>Reads through the actual CLR wrapper of an owner.</summary>
    /// <param name="target">The framework owner.</param>
    /// <returns>The effective language.</returns>
    private static XmlLanguage ReadLanguage(DependencyObject target) => target is FrameworkElement element
        ? element.Language
        : ((FrameworkContentElement)target).Language;

    /// <summary>Writes through the actual CLR wrapper of an owner.</summary>
    /// <param name="target">The framework owner.</param>
    /// <param name="language">The local language.</param>
    private static void WriteLanguage(DependencyObject target, XmlLanguage language)
    {
        if (target is FrameworkElement element)
        {
            element.Language = language;
        }
        else
        {
            ((FrameworkContentElement)target).Language = language;
        }
    }

    /// <summary>Checks the exact native accessor shape, including its return metadata.</summary>
    /// <param name="accessor">The declared language accessor.</param>
    /// <param name="returnType">The native return type.</param>
    /// <param name="parameterCount">The native parameter count.</param>
    /// <returns>The assertions.</returns>
    private static async Task VerifyLanguageAccessor(
        MethodInfo accessor,
        Type returnType,
        int parameterCount)
    {
        const MethodAttributes Attributes = MethodAttributes.Public | MethodAttributes.HideBySig | MethodAttributes.SpecialName;
        await Assert.That(accessor.Attributes).IsEqualTo(Attributes);
        await Assert.That(accessor.GetMethodImplementationFlags()).IsEqualTo(MethodImplAttributes.IL);
        await Assert.That(accessor.CallingConvention).IsEqualTo(CallingConventions.Standard | CallingConventions.HasThis);
        await Assert.That(accessor.ReturnType).IsEqualTo(returnType);
        await Assert.That(accessor.GetParameters().Length).IsEqualTo(parameterCount);
        await Assert.That(accessor.ReturnParameter.Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(accessor.ReturnParameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(accessor.ReturnParameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
    }

    /// <summary>Checks the native setter value parameter shape and effective oblivious nullability.</summary>
    /// <param name="parameter">The declared setter value parameter.</param>
    /// <returns>The assertions.</returns>
    private static async Task VerifyLanguageValueParameter(ParameterInfo parameter)
    {
        var nullability = new NullabilityInfoContext().Create(parameter);
        await Assert.That(parameter.Name).IsEqualTo("value");
        await Assert.That(parameter.ParameterType).IsEqualTo(typeof(XmlLanguage));
        await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
        await Assert.That(parameter.HasDefaultValue).IsFalse();
        await Assert.That(parameter.GetRequiredCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(parameter.GetOptionalCustomModifiers().Length).IsEqualTo(0);
        await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Detects raw compiler nullable metadata on a member or parameter.</summary>
    /// <param name="attributes">The actual emitted attributes.</param>
    /// <returns>Whether nullable attributes are present.</returns>
    private static bool HasNullableAttributes(IList<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
            {
                return true;
            }
        }

        return false;
    }
}
