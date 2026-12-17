// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the dependency-property descriptor members that use registered type descriptions while reflection discovery is off.</summary>
[NotInParallel]
public sealed class DescriptorReflectionSwitchTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The count assigned to the described child.</summary>
    private const int ChildCount = 5;

    /// <summary>With reflection discovery off, the converter comes from the registered property type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterComesFromRegisteredTypeWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RegisterOwner();
        RuntimeTypeRegistration<int>.RegisterConverter();
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(ReflectionSwitchOwner.CountProperty, typeof(ReflectionSwitchOwner))!;

            await Assert.That(descriptor.Converter).IsTypeOf<Int32Converter>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, the editor is not created and child properties come from registered types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorAndChildPropertiesUseRegisteredTypesWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RegisterOwner();
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(ReflectionSwitchOwner.CountProperty, typeof(ReflectionSwitchOwner))!;
            var child = new PlainCountedChild { Count = ChildCount };
            var browsable = new Attribute[] { new BrowsableAttribute(true) };
            var unmatched = new Attribute[] { new System.ComponentModel.CategoryAttribute("no such category") };

            await Assert.That(descriptor.GetEditor(typeof(object))).IsNull();
            await Assert.That(descriptor.GetChildProperties(child, null!)[nameof(PlainCountedChild.Count)]).IsNotNull();
            await Assert.That(descriptor.GetChildProperties(child, browsable)[nameof(PlainCountedChild.Count)]).IsNotNull();
            await Assert.That(descriptor.GetChildProperties(child, unmatched)[nameof(PlainCountedChild.Count)]).IsNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery on, the converter and child properties are the ordinary descriptor results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterAndChildPropertiesUseReflectionWhenItIsOn()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var descriptor = DependencyPropertyDescriptor.FromProperty(ReflectionSwitchOwner.CountProperty, typeof(ReflectionSwitchOwner))!;
            var child = new ReflectionSwitchOwner { Count = ChildCount };

            await Assert.That(descriptor.Converter).IsTypeOf<Int32Converter>();
            await Assert.That(descriptor.GetChildProperties(child, null!)[nameof(ReflectionSwitchOwner.Count)]).IsNotNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Registers the described owner for converter, component-model and CLR property lookup without reflection.</summary>
    private static void RegisterOwner()
    {
        RuntimeTypeRegistration<ReflectionSwitchOwner>.RegisterConverter();
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ReflectionSwitchOwner));
        TypeDescriptor.RegisterType<PlainCountedChild>();
    }
}
