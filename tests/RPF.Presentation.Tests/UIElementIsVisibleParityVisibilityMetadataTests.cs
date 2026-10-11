// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF metadata on visibility-related properties.</summary>
public sealed class UIElementIsVisibleParityVisibilityMetadataTests
{
    /// <summary>Visibility and opacity have the same direct localization metadata as WPF.</summary>
    /// <param name="propertyName">The property to inspect.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(UIElement.Visibility))]
    [Arguments(nameof(UIElement.Opacity))]
    public async Task PropertyHasWpfLocalizabilityMetadata(string propertyName)
    {
        var property = typeof(UIElement).GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        CustomAttributeData? metadata = null;
        var count = 0;
        foreach (var attribute in property.GetCustomAttributesData())
        {
            if (attribute.AttributeType == typeof(LocalizabilityAttribute))
            {
                count++;
                metadata = attribute;
            }
        }

        var instance = property.GetCustomAttribute<LocalizabilityAttribute>(inherit: false);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(metadata).IsNotNull();
        await Assert.That(metadata!.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(metadata.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(LocalizationCategory));
        await Assert.That(metadata.ConstructorArguments[0].Value).IsEqualTo((int)LocalizationCategory.None);
        await Assert.That(metadata.NamedArguments.Count).IsEqualTo(1);
        await Assert.That(metadata.NamedArguments[0].MemberName).IsEqualTo(nameof(LocalizabilityAttribute.Readability));
        await Assert.That(metadata.NamedArguments[0].IsField).IsFalse();
        await Assert.That(metadata.NamedArguments[0].TypedValue.ArgumentType).IsEqualTo(typeof(Readability));
        await Assert.That(metadata.NamedArguments[0].TypedValue.Value).IsEqualTo((int)Readability.Unreadable);
        await Assert.That(instance).IsNotNull();
        await Assert.That(instance!.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(instance.Readability).IsEqualTo(Readability.Unreadable);
        await Assert.That(instance.Modifiability).IsEqualTo(Modifiability.Modifiable);
    }

    /// <summary>RenderSize has the same direct designer serialization metadata as WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RenderSizeHasWpfDesignerSerializationMetadata()
    {
        var property = typeof(UIElement).GetProperty(nameof(UIElement.RenderSize), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        CustomAttributeData? metadata = null;
        var count = 0;
        foreach (var attribute in property.GetCustomAttributesData())
        {
            if (attribute.AttributeType == typeof(DesignerSerializationVisibilityAttribute))
            {
                count++;
                metadata = attribute;
            }
        }

        var instance = property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>(inherit: false);
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(metadata).IsNotNull();
        await Assert.That(metadata!.ConstructorArguments.Count).IsEqualTo(1);
        await Assert.That(metadata.ConstructorArguments[0].ArgumentType).IsEqualTo(typeof(DesignerSerializationVisibility));
        await Assert.That(metadata.ConstructorArguments[0].Value).IsEqualTo((int)DesignerSerializationVisibility.Hidden);
        await Assert.That(metadata.NamedArguments.Count).IsEqualTo(0);
        await Assert.That(instance).IsNotNull();
        await Assert.That(instance!.Visibility).IsEqualTo(DesignerSerializationVisibility.Hidden);
    }
}
