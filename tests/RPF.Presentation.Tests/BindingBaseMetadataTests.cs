// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical binding metadata and explicitly assigned serialization presence.</summary>
public sealed class BindingBaseMetadataTests
{
    /// <summary>The service-provider parameter position.</summary>
    private const int ServiceProviderIndex = 0;

    /// <summary>The single declared attribute expected for each metadata contract.</summary>
    private const int SingleDeclaration = 1;

    /// <summary>Checks the common definition declares the canonical localization and markup contracts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommonDefinitionDeclaresCanonicalClassMetadata()
    {
        var type = typeof(BindingBase);
        var localization = type.GetCustomAttribute<LocalizabilityAttribute>(inherit: false)!;
        var result = type.GetCustomAttribute<MarkupExtensionReturnTypeAttribute>(inherit: false)!;
        await Assert.That(type.GetCustomAttributes(typeof(LocalizabilityAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(type.GetCustomAttributes(typeof(MarkupExtensionReturnTypeAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(localization.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(localization.Modifiability).IsEqualTo(Modifiability.Unmodifiable);
        await Assert.That(localization.Readability).IsEqualTo(Readability.Unreadable);
        await Assert.That(result.ReturnType).IsEqualTo(typeof(object));
    }

    /// <summary>Checks property defaults carry distinct null and empty-string metadata values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FormattingAndGroupDefaultsDeclareCanonicalValues()
    {
        var format = typeof(BindingBase).GetProperty(nameof(BindingBase.StringFormat))!;
        var group = typeof(BindingBase).GetProperty(nameof(BindingBase.BindingGroupName))!;
        await Assert.That(format.GetCustomAttributes(typeof(DefaultValueAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(group.GetCustomAttributes(typeof(DefaultValueAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(format.GetCustomAttribute<DefaultValueAttribute>()!.Value).IsNull();
        await Assert.That(group.GetCustomAttribute<DefaultValueAttribute>()!.Value).IsEqualTo(string.Empty);
    }

    /// <summary>Checks serialization methods retain their canonical browsing annotation.</summary>
    /// <param name="methodName">The serialization method to inspect.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(BindingBase.ShouldSerializeFallbackValue))]
    [Arguments(nameof(BindingBase.ShouldSerializeTargetNullValue))]
    public async Task SerializationMethodsAreHiddenFromEditors(string methodName)
    {
        var method = typeof(BindingBase).GetMethod(methodName)!;
        var browsing = method.GetCustomAttribute<EditorBrowsableAttribute>(inherit: false)!;
        await Assert.That(method.DeclaringType).IsEqualTo(typeof(BindingBase));
        await Assert.That(method.GetCustomAttributes(typeof(EditorBrowsableAttribute), inherit: false).Length).IsEqualTo(SingleDeclaration);
        await Assert.That(browsing.State).IsEqualTo(EditorBrowsableState.Never);
        await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
    }

    /// <summary>Checks existing reference-valued properties retain the canonical oblivious contract.</summary>
    /// <param name="propertyName">The property to inspect.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(BindingBase.FallbackValue))]
    [Arguments(nameof(BindingBase.TargetNullValue))]
    [Arguments(nameof(BindingBase.StringFormat))]
    [Arguments(nameof(BindingBase.BindingGroupName))]
    public async Task PublicPropertiesHaveObliviousNullability(string propertyName)
    {
        var property = typeof(BindingBase).GetProperty(propertyName)!;
        var information = new NullabilityInfoContext().Create(property);
        await Assert.That(information.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(information.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Checks the markup override accepts the canonical oblivious service provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupOverrideHasObliviousServiceProvider()
    {
        var method = typeof(BindingBase).GetMethod(nameof(BindingBase.ProvideValue))!;
        var provider = method.GetParameters()[ServiceProviderIndex];
        var context = new NullabilityInfoContext();
        await Assert.That(context.Create(provider).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(method.IsFinal).IsTrue();
    }

    /// <summary>Checks fresh definitions have sentinel values without explicit serialization presence.</summary>
    /// <param name="multiBinding">Whether to inspect a composite binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnassignedDefinitionsHaveCanonicalDefaults(bool multiBinding)
    {
        var definition = CreateDefinition(multiBinding);
        await Assert.That(ReferenceEquals(definition.FallbackValue, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(ReferenceEquals(definition.TargetNullValue, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(definition.StringFormat).IsNull();
        await Assert.That(definition.BindingGroupName).IsEqualTo(string.Empty);
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsFalse();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsFalse();
    }

    /// <summary>Checks assigning the actual unavailable sentinel still records fallback presence.</summary>
    /// <param name="multiBinding">Whether to inspect a composite binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitUnavailableFallbackRetainsSerializationPresence(bool multiBinding)
    {
        var definition = CreateDefinition(multiBinding);
        definition.FallbackValue = DependencyProperty.UnsetValue;
        await Assert.That(ReferenceEquals(definition.FallbackValue, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsTrue();
        await Assert.That(TypeDescriptor.GetProperties(definition)[nameof(BindingBase.FallbackValue)]!.ShouldSerializeValue(definition)).IsTrue();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsFalse();
    }

    /// <summary>Checks assigning the actual unavailable sentinel still records null-replacement presence.</summary>
    /// <param name="multiBinding">Whether to inspect a composite binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitUnavailableNullReplacementRetainsSerializationPresence(bool multiBinding)
    {
        var definition = CreateDefinition(multiBinding);
        definition.TargetNullValue = DependencyProperty.UnsetValue;
        await Assert.That(ReferenceEquals(definition.TargetNullValue, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsTrue();
        await Assert.That(TypeDescriptor.GetProperties(definition)[nameof(BindingBase.TargetNullValue)]!.ShouldSerializeValue(definition)).IsTrue();
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsFalse();
    }

    /// <summary>Checks real null and empty-string assignments retain values and explicit presence.</summary>
    /// <param name="multiBinding">Whether to inspect a composite binding.</param>
    /// <param name="value">The actual null or empty-string assignment.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, null)]
    [Arguments(true, null)]
    [Arguments(false, "")]
    [Arguments(true, "")]
    public async Task ExplicitNullAndEmptyValuesParticipateInSerialization(bool multiBinding, object? value)
    {
        var definition = CreateDefinition(multiBinding);
        definition.FallbackValue = value;
        definition.TargetNullValue = value;
        await Assert.That(ReferenceEquals(definition.FallbackValue, value)).IsTrue();
        await Assert.That(ReferenceEquals(definition.TargetNullValue, value)).IsTrue();
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsTrue();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsTrue();
        definition.FallbackValue = DependencyProperty.UnsetValue;
        definition.TargetNullValue = DependencyProperty.UnsetValue;
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsTrue();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsTrue();
    }

    /// <summary>Checks explicit formatting and group defaults remain omitted by component serialization.</summary>
    /// <param name="multiBinding">Whether to inspect a composite binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitFormattingAndGroupDefaultsRemainSerializationDefaults(bool multiBinding)
    {
        var definition = CreateDefinition(multiBinding);
        definition.StringFormat = null;
        definition.BindingGroupName = string.Empty;
        var properties = TypeDescriptor.GetProperties(definition);
        await Assert.That(definition.StringFormat).IsNull();
        await Assert.That(definition.BindingGroupName).IsEqualTo(string.Empty);
        await Assert.That(properties[nameof(BindingBase.StringFormat)]!.ShouldSerializeValue(definition)).IsFalse();
        await Assert.That(properties[nameof(BindingBase.BindingGroupName)]!.ShouldSerializeValue(definition)).IsFalse();
    }

    /// <summary>Creates an actual concrete definition without attaching or sealing it.</summary>
    /// <param name="multiBinding">Whether to create a composite binding.</param>
    /// <returns>The common binding definition.</returns>
    private static BindingBase CreateDefinition(bool multiBinding) => multiBinding ? new MultiBinding() : new Binding();
}
