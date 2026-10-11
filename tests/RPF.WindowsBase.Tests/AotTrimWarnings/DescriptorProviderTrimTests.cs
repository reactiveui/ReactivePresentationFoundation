// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using MS.Internal.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the component-model members whose trim annotations changed, through the provider and TypeDescriptor entry points.</summary>
[NotInParallel]
public sealed class DescriptorProviderTrimTests
{
    /// <summary>The Count value assigned in the value-read and filter tests.</summary>
    private const int CountValue = 3;

    /// <summary>The public WPF descriptor keeps its native metadata while its internal adapter matches the base trim contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverrideTrimAnnotationsRespectPublicAndInternalContracts()
    {
        var publicType = typeof(DependencyPropertyDescriptor);
        var internalType = typeof(DependencyObjectProvider).Assembly.GetType("MS.Internal.ComponentModel.DependencyObjectPropertyDescriptor", throwOnError: true)!;
        foreach (var name in new[] { "get_Converter", "GetChildProperties", "GetEditor" })
        {
            var parameters = name switch
            {
                "GetChildProperties" => new[] { typeof(object), typeof(Attribute[]) },
                "GetEditor" => new[] { typeof(Type) },
                _ => Type.EmptyTypes,
            };
            var publicMethod = publicType.GetMethod(name, parameters)!;
            var internalMethod = internalType.GetMethod(name, parameters)!;
            var baseMethod = typeof(PropertyDescriptor).GetMethod(name, parameters)!;
            await Assert.That(baseMethod.IsDefined(typeof(RequiresUnreferencedCodeAttribute), inherit: false)).IsTrue();
            await Assert.That(publicMethod.IsDefined(typeof(RequiresUnreferencedCodeAttribute), inherit: false)).IsFalse();
            await Assert.That(internalMethod.IsDefined(typeof(RequiresUnreferencedCodeAttribute), inherit: false)).IsTrue();
        }
    }

    /// <summary>The provider's typed descriptor exposes the dependency property of the requested type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProviderTypeDescriptorExposesDependencyProperty()
    {
        var descriptor = new DependencyObjectProvider().GetTypeDescriptor(typeof(AotTrimDescriptorOwner), new AotTrimDescriptorOwner());
        var property = descriptor.GetProperties()[nameof(AotTrimDescriptorOwner.Count)];

        await Assert.That(property).IsNotNull();
        await Assert.That(property?.PropertyType).IsEqualTo(typeof(int));
    }

    /// <summary>The extended provider view for an instance is the framework's instance descriptor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProviderExtendedDescriptorIsInstanceView()
    {
        var descriptor = new DependencyObjectProvider().GetExtendedTypeDescriptor(new AotTrimDescriptorOwner());

        await Assert.That(descriptor).IsTypeOf<APCustomTypeDescriptor>();
    }

    /// <summary>TypeDescriptor exposes the dependency property value through the descriptor chain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeDescriptorPropertyReadsDependencyPropertyValue()
    {
        var owner = new AotTrimDescriptorOwner { Count = CountValue };
        var property = TypeDescriptor.GetProperties(owner)[nameof(AotTrimDescriptorOwner.Count)];

        await Assert.That(property?.GetValue(owner)).IsEqualTo(CountValue);
    }

    /// <summary>The set-values filter keeps only properties with a local value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetValuesFilterSelectsOnlyLocallySetProperties()
    {
        var owner = new AotTrimDescriptorOwner { Count = CountValue };
        var filter =new Attribute[] { new PropertyFilterAttribute(PropertyFilterOptions.SetValues) };
        var properties = TypeDescriptor.GetProperties(owner, filter);

        await Assert.That(properties[nameof(AotTrimDescriptorOwner.Count)]).IsNotNull();
        await Assert.That(properties[nameof(AotTrimDescriptorOwner.Label)]).IsNull();
    }

    /// <summary>The default property comes from the owner's DefaultPropertyAttribute.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultPropertyComesFromDeclaredAttribute()
    {
        var property = TypeDescriptor.GetDefaultProperty(new AotTrimDescriptorOwner());

        await Assert.That(property?.Name).IsEqualTo(nameof(AotTrimDescriptorOwner.Count));
    }

    /// <summary>Event enumeration accepts an attribute filter and returns a collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EventsAcceptAttributeFilter()
    {
        var events = TypeDescriptor.GetEvents(new AotTrimDescriptorOwner(), [BrowsableAttribute.Yes]);

        await Assert.That(events).IsNotNull();
    }

    /// <summary>An owner without an EditorAttribute has no editor for a requested base type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditorIsNullWithoutEditorAttribute()
    {
        var editor = TypeDescriptor.GetEditor(new AotTrimDescriptorOwner(), typeof(object));

        await Assert.That(editor).IsNull();
    }
}
