// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF localization metadata on thickness values.</summary>
public sealed class ThicknessLocalizationMetadataTests
{
    /// <summary>Reflection exposes the WPF localization category and readability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReflectionExposesLocalizationMetadata()
    {
        var metadata = Attribute.GetCustomAttribute(typeof(Thickness), typeof(LocalizabilityAttribute)) as LocalizabilityAttribute;
        await Assert.That(metadata).IsNotNull();
        await Assert.That(metadata!.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(metadata.Readability).IsEqualTo(Readability.Unreadable);
    }

    /// <summary>Component-model tooling can read the same localization metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeDescriptorExposesLocalizationMetadata()
    {
        var metadata = TypeDescriptor.GetAttributes(typeof(Thickness))[typeof(LocalizabilityAttribute)] as LocalizabilityAttribute;
        await Assert.That(metadata).IsNotNull();
        await Assert.That(metadata!.Category).IsEqualTo(LocalizationCategory.None);
        await Assert.That(metadata.Readability).IsEqualTo(Readability.Unreadable);
    }
}
