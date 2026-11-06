// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Preserves layout for application data and validation-site properties, as observed on WPF 10.0.13.</summary>
public sealed class ValidationSiteLayoutParityTests
{
    /// <summary>Native framework metadata declares no layout effects on these identifiers.</summary>
    /// <param name="propertyName">The dependency-property identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Tag")]
    [Arguments("ValidationAdornerSite")]
    [Arguments("ValidationAdornerSiteFor")]
    public async Task MetadataMatchesNativeFrameworkTypeAndFlags(string propertyName)
    {
        var property = GetProperty(propertyName);
        var metadata = property.GetMetadata(typeof(FrameworkElement));
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        var framework = (FrameworkPropertyMetadata)metadata;
        await Assert.That(framework.AffectsMeasure || framework.AffectsArrange || framework.AffectsRender ||
            framework.AffectsParentMeasure || framework.AffectsParentArrange || framework.Inherits || framework.IsNotDataBindable).IsFalse();
        await Assert.That(framework.DefaultValue).IsNull();
        await Assert.That(framework.PropertyChangedCallback is not null).IsEqualTo(propertyName != "Tag");
    }

    /// <summary>Setting and clearing native non-layout properties retains both accepted layout caches.</summary>
    /// <param name="propertyName">The dependency-property identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Tag")]
    [Arguments("ValidationAdornerSite")]
    [Arguments("ValidationAdornerSiteFor")]
    public async Task LocalValueAndClearPreserveAcceptedLayout(string propertyName)
    {
        const double extent = 100;
        var property = GetProperty(propertyName);
        var target = new FrameworkElement();
        var site = new FrameworkElement();
        target.Measure(new(extent, extent));
        target.Arrange(new(0, 0, extent, extent));
        target.SetValue(property, site);
        await Assert.That(target.IsMeasureValid && target.IsArrangeValid).IsTrue();
        if (propertyName == "ValidationAdornerSite")
        {
            await Assert.That(Validation.GetValidationAdornerSiteFor(site)).IsSameReferenceAs(target);
        }
        else if (propertyName == "ValidationAdornerSiteFor")
        {
            await Assert.That(Validation.GetValidationAdornerSite(site)).IsSameReferenceAs(target);
        }

        target.ClearValue(property);
        await Assert.That(target.IsMeasureValid && target.IsArrangeValid).IsTrue();
        await Assert.That(target.GetValue(property)).IsNull();
        if (propertyName == "ValidationAdornerSite")
        {
            await Assert.That(Validation.GetValidationAdornerSiteFor(site)).IsNull();
        }
        else if (propertyName == "ValidationAdornerSiteFor")
        {
            await Assert.That(Validation.GetValidationAdornerSite(site)).IsNull();
        }
    }

    /// <summary>Native Tag bindings retain accepted measurement and arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TagBindingPreservesAcceptedLayout()
    {
        const double extent = 100;
        var target = new FrameworkElement();
        var source = new object();
        target.Measure(new(extent, extent));
        target.Arrange(new(0, 0, extent, extent));
        _ = target.SetBinding(FrameworkElement.TagProperty, new Binding { Source = source });
        await Assert.That(target.Tag).IsSameReferenceAs(source);
        await Assert.That(target.IsMeasureValid && target.IsArrangeValid).IsTrue();
    }

    /// <summary>Resolves the native identifiers without reflection.</summary>
    /// <param name="propertyName">The dependency-property identifier.</param>
    /// <returns>The requested dependency property.</returns>
    private static DependencyProperty GetProperty(string propertyName) => propertyName switch
    {
        "Tag" => FrameworkElement.TagProperty,
        "ValidationAdornerSite" => Validation.ValidationAdornerSiteProperty,
        _ => Validation.ValidationAdornerSiteForProperty,
    };
}
