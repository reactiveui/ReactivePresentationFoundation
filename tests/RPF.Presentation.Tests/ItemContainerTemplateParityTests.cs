// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF item container template contract.</summary>
public sealed class ItemContainerTemplateParityTests
{
    /// <summary>The public type and key getter match WPF metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TypeAndKeyMetadataMatchReference()
    {
        var type = typeof(ItemContainerTemplate);
        var attribute = type.GetCustomAttribute<DictionaryKeyPropertyAttribute>(false);
        var constructor = type.GetConstructor(Type.EmptyTypes);
        var property = type.GetProperty(nameof(ItemContainerTemplate.ItemContainerTemplateKey), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(type.IsPublic && !type.IsSealed && !type.IsAbstract).IsTrue();
        await Assert.That(type.BaseType).IsEqualTo(typeof(DataTemplate));
        await Assert.That(attribute!.Name).IsEqualTo(nameof(ItemContainerTemplate.ItemContainerTemplateKey));
        await Assert.That(constructor).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(property.GetMethod!.GetCustomAttributesData().Count).IsEqualTo(0);
    }

    /// <summary>The getter creates a new key for each current data type.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task KeysTrackTypeAndAreNewEqualInstances()
    {
        var template = new ItemContainerTemplate();
        var initial = template.ItemContainerTemplateKey;
        template.DataType = typeof(Button);
        var first = template.ItemContainerTemplateKey;
        var second = template.ItemContainerTemplateKey;
        template.DataType = "item";
        var textKey = template.ItemContainerTemplateKey;
        await Assert.That(initial).IsNull();
        await Assert.That(first).IsTypeOf<ItemContainerTemplateKey>();
        await Assert.That(first).IsEqualTo(new ItemContainerTemplateKey(typeof(Button)));
        await Assert.That(first).IsEqualTo(second);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(textKey).IsEqualTo(new ItemContainerTemplateKey("item"));
    }

    /// <summary>Inherited template sealing preserves the data type and its key.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SealedTemplateRetainsItsKey()
    {
        var template = new ItemContainerTemplate { DataType = typeof(Button) };
        template.Seal();
        var key = template.ItemContainerTemplateKey;
        var isSealed = template.IsSealed;
        await Assert.That(() => template.DataType = typeof(TextBlock)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(isSealed).IsTrue();
        await Assert.That(key).IsEqualTo(new ItemContainerTemplateKey(typeof(Button)));
    }

    /// <summary>XAML schema exposes the specialized key and explicit dictionary loading retains it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task XamlSchemaAndExplicitKeyExposeContainerTemplateKey()
    {
        var schema = new XamlSchemaContext();
        var alias = schema.GetXamlType(typeof(ItemContainerTemplate)).GetAliasedProperty(XamlLanguage.Key);
        var dictionary = (ResourceDictionary)WpfXamlReader.Parse("""
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <ItemContainerTemplate x:Key="container" DataType="{x:Type Button}" />
            </ResourceDictionary>
            """);
        var template = (ItemContainerTemplate)dictionary["container"];
        var key = template.ItemContainerTemplateKey;
        await Assert.That(alias.Name).IsEqualTo(nameof(ItemContainerTemplate.ItemContainerTemplateKey));
        await Assert.That(key).IsEqualTo(new ItemContainerTemplateKey(typeof(Button)));
    }
}
