// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native attached descriptor attribute precedence and provider expansion.</summary>
public sealed partial class DescriptorAttributeTests
{
    /// <summary>The authoritative property default.</summary>
    private const int Default = 3;

    /// <summary>The attached getter category.</summary>
    private const string GetterCategory = "Getter";

    /// <summary>The property-type category.</summary>
    private const string TypeCategory = "Type";

    /// <summary>The imported type category.</summary>
    private const string ProviderCategory = "Provider";

    /// <summary>Getter attributes win normal identity conflicts while the last raw read-only declaration wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterAndPropertyTypeAttributesHaveNativePrecedence()
    {
        var descriptor = DependencyPropertyDescriptor.FromProperty(AttachedOwner.RawProperty, typeof(DependencyObject));
        await Assert.That(descriptor.Category).IsEqualTo(GetterCategory);
        await Assert.That(descriptor.IsReadOnly).IsFalse();
        var categories = 0;
        foreach (Attribute attribute in descriptor.Attributes)
        {
            if (attribute is System.ComponentModel.CategoryAttribute)
            {
                categories++;
            }
        }

        await Assert.That(categories).IsEqualTo(1);
        await Assert.That(((DefaultValueAttribute)descriptor.Attributes[typeof(DefaultValueAttribute)]!).Value).IsNull();
    }

    /// <summary>Providers can reference types or named properties, methods and fields; empty names select the type.</summary>
    /// <param name="kind">The declared provider route.</param>
    /// <param name="category">The native category result.</param>
    /// <param name="readOnly">The native read-only result.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("type", ProviderCategory, true)]
    [Arguments("member", nameof(Provided.Member), false)]
    [Arguments("method", nameof(Provided.Method), false)]
    [Arguments("field", nameof(Provided.Field), false)]
    [Arguments("empty", ProviderCategory, true)]
    [Arguments("absent", "Misc", false)]
    public async Task ProviderAttributesResolveTheActualMember(string kind, string category, bool readOnly)
    {
        var property = kind switch
        {
            "type" => AttachedOwner.ProvidedProperty,
            "member" => AttachedOwner.NamedProperty,
            "method" => AttachedOwner.MethodProperty,
            "field" => AttachedOwner.FieldProperty,
            "empty" => AttachedOwner.EmptyProperty,
            _ => AttachedOwner.AbsentProperty,
        };
        var descriptor = DependencyPropertyDescriptor.FromProperty(property, typeof(DependencyObject));
        await Assert.That(descriptor.Category).IsEqualTo(category);
        await Assert.That(descriptor.IsReadOnly).IsEqualTo(readOnly);
        await Assert.That(((DefaultValueAttribute)descriptor.Attributes[typeof(DefaultValueAttribute)]!).Value).IsEqualTo(Default);
        var providers = 0;
        foreach (Attribute attribute in descriptor.Attributes)
        {
            if (attribute is AttributeProviderAttribute)
            {
                providers++;
            }
        }

        await Assert.That(providers).IsEqualTo(1);
    }
}
