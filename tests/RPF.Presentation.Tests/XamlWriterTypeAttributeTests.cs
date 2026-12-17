// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Markup.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks type-level attributes used by XAML writer markup objects.</summary>
[NotInParallel]
public sealed class XamlWriterTypeAttributeTests
{
    /// <summary>The writer observes current type providers but does not substitute instance attributes.</summary>
    /// <param name="reflectionEnabled">Whether ordinary attribute discovery is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TypeAttributesAndWrappersFollowTypeProvider(bool reflectionEnabled)
    {
        const string SwitchName = "RPF.XamlWriterAttributeReflectionFallbackEnabled";
        var previous = !AppContext.TryGetSwitch(SwitchName, out var enabled) || enabled;
        RPF.RuntimeTypeRegistration<AttributeProbe>.RegisterConverter();
        var value = new AttributeProbe();
        var typeProvider = TypeDescriptor.AddAttributes(typeof(AttributeProbe), new DescriptionAttribute("type"), new ContentWrapperAttribute(typeof(WrapperProbe)));
        var instanceProvider = TypeDescriptor.AddAttributes(value, new DescriptionAttribute("instance"));
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, reflectionEnabled);
            var attributes = MarkupWriter.GetMarkupObjectFor(value).Attributes;
            await Assert.That((attributes[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("type");
            var method = typeof(MarkupWriter).GetMethod("GetWrapperTypes", BindingFlags.Static | BindingFlags.NonPublic)!;
            var wrappers = (List<Type>)method.Invoke(null, [typeof(AttributeProbe)])!;
            await Assert.That(wrappers.Contains(typeof(WrapperProbe))).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
            TypeDescriptor.RemoveProvider(instanceProvider, value);
            TypeDescriptor.RemoveProvider(typeProvider, typeof(AttributeProbe));
        }

        var restored = MarkupWriter.GetMarkupObjectFor(value).Attributes;
        await Assert.That((restored[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("original");
    }

    /// <summary>Factory markup objects use the current attributes of their represented type.</summary>
    /// <param name="reflectionEnabled">Whether ordinary attribute discovery is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FactoryAttributesFollowTypeProvider(bool reflectionEnabled)
    {
        const string SwitchName = "RPF.XamlWriterAttributeReflectionFallbackEnabled";
        var previous = !AppContext.TryGetSwitch(SwitchName, out var enabled) || enabled;
        RPF.RuntimeTypeRegistration<FactoryProbe>.RegisterConverter();
        var provider = TypeDescriptor.AddAttributes(typeof(FactoryProbe), new DescriptionAttribute("factory"));
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, reflectionEnabled);
            var markupType = typeof(MarkupWriter).Assembly.GetType("System.Windows.Markup.Primitives.FrameworkElementFactoryMarkupObject")!;
            var constructor = markupType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(FrameworkElementFactory), typeof(XamlDesignerSerializationManager)], null)!;
            var markup = (MarkupObject)constructor.Invoke([new FrameworkElementFactory(typeof(FactoryProbe)), new XamlDesignerSerializationManager(null!)]);
            await Assert.That((markup.Attributes[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("factory");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
            TypeDescriptor.RemoveProvider(provider, typeof(FactoryProbe));
        }
    }

    /// <summary>The default attribute path retains a type provider installed before registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultAttributePathRetainsEarlyProvider()
    {
        const string SwitchName = "RPF.XamlWriterAttributeReflectionFallbackEnabled";
        const string GeneralSwitch = "RPF.ReflectionFallbackEnabled";
        const string Early = "early";
        var previous = !AppContext.TryGetSwitch(SwitchName, out var enabled) || enabled;
        var previousGeneral = AppContext.TryGetSwitch(GeneralSwitch, out var generalEnabled) ? generalEnabled : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported;
        var provider = TypeDescriptor.AddAttributes(typeof(EarlyAttributeProbe), new DescriptionAttribute(Early));
        try
        {
            RPF.RuntimeTypeRegistration<EarlyAttributeProbe>.RegisterConverter();
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, true);
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, true);
            var attributes = MarkupWriter.GetMarkupObjectFor(new EarlyAttributeProbe()).Attributes;
            await Assert.That((attributes[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo(Early);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, previousGeneral);
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
            TypeDescriptor.RemoveProvider(provider, typeof(EarlyAttributeProbe));
        }
    }

    /// <summary>With the general reflection switch off, the writer does not discover the attributes of a type that was never registered, even when its own switch is on.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneralReflectionSwitchOffReadsOnlyRegisteredTypes()
    {
        const string SwitchName = "RPF.XamlWriterAttributeReflectionFallbackEnabled";
        const string GeneralSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = !AppContext.TryGetSwitch(SwitchName, out var enabled) || enabled;
        var previousGeneral = AppContext.TryGetSwitch(GeneralSwitch, out var generalEnabled) ? generalEnabled : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, true);
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, true);
            var discovered = MarkupWriter.GetMarkupObjectFor(new UnregisteredAttributeProbe()).Attributes;
            await Assert.That((discovered[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("declared");
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, false);
            await Assert.That(static () => MarkupWriter.GetMarkupObjectFor(new UnregisteredAttributeProbe()).Attributes).Throws<InvalidOperationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(GeneralSwitch, previousGeneral);
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchName, previous);
        }
    }

    /// <summary>Provides a type attribute and a simple property.</summary>
    [Description("original")]
    public sealed class AttributeProbe
    {
        /// <summary>Gets or sets a sample value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Identifies the wrapper supplied by the test provider.</summary>
    public sealed class WrapperProbe
    {
        /// <summary>Gets or sets a sample value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Supplies a framework-element type for factory markup.</summary>
    public sealed class FactoryProbe : FrameworkElement
    {
        /// <summary>Gets or sets a sample value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Supplies a type that is never registered with RPF.</summary>
    [Description("declared")]
    public sealed class UnregisteredAttributeProbe
    {
        /// <summary>Gets or sets a sample value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>Supplies a type whose provider is installed before its registration.</summary>
    public sealed class EarlyAttributeProbe
    {
        /// <summary>Gets or sets a sample value.</summary>
        public string Value { get; set; } = string.Empty;
    }
}
