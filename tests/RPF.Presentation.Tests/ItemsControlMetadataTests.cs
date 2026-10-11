// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks native designer and nullable metadata on the direct item properties.</summary>
public sealed class ItemsControlMetadataTests
{
    /// <summary>The framework-specific category identity, distinct from CategoryAttribute.</summary>
    private const string CategoryTypeName = "System.Windows.CustomCategoryAttribute";

    /// <summary>The native category resource selector.</summary>
    private const string ContentCategory = "Content";

    /// <summary>Both item properties expose the native category and oblivious reference contract.</summary>
    /// <param name="name">The property to inspect.</param>
    /// <param name="visibility">The native serialization mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(ItemsControl.Items), DesignerSerializationVisibility.Content)]
    [Arguments(nameof(ItemsControl.ItemsSource), DesignerSerializationVisibility.Hidden)]
    public async Task DirectItemPropertiesMatchNativeMetadata(string name, DesignerSerializationVisibility visibility)
    {
        var property = typeof(ItemsControl).GetProperty(name)!;
        var category = property.GetCustomAttribute<System.ComponentModel.CategoryAttribute>()!;
        var categoryType = category.GetType();
        var constructor = categoryType.GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(string)], null)!;
        var nullable = new NullabilityInfoContext().Create(property);

        await Assert.That(property.GetCustomAttribute<BindableAttribute>()!.Bindable).IsTrue();
        await Assert.That(property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()!.Visibility).IsEqualTo(visibility);
        await Assert.That(categoryType.FullName).IsEqualTo(CategoryTypeName);
        await Assert.That(categoryType.Assembly).IsSameReferenceAs(typeof(ItemsControl).Assembly);
        await Assert.That(categoryType.IsPublic).IsFalse();
        await Assert.That(categoryType.IsSealed && constructor.IsAssembly).IsTrue();
        await Assert.That(category.Category).IsEqualTo(ContentCategory);
        await Assert.That(nullable.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(nullable.WriteState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Designer categories follow UI-culture parent fallback independently of ordinary categories.</summary>
    /// <param name="cultureName">The requested UI culture.</param>
    /// <param name="expected">The captured native content category.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("fr-CA", "Contenu")]
    [Arguments("pt-PT", ContentCategory)]
    [Arguments("zh-TW", "內容")]
    [Arguments("en-US", ContentCategory)]
    public async Task DesignerCategoryUsesNativeCultureFallback(string cultureName, string expected)
    {
        var previous = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = new(cultureName);
            var property = typeof(ItemsControl).GetProperty(nameof(ItemsControl.Items))!;
            var category = property.GetCustomAttribute<System.ComponentModel.CategoryAttribute>()!;
            await Assert.That(category.Category).IsEqualTo(expected);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = previous;
        }
    }
}
