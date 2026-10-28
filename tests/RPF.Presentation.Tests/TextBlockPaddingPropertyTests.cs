// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native shared text padding property and its component validator.</summary>
public sealed class TextBlockPaddingPropertyTests
{
    /// <summary>Shares native registration ownership, defaults and layout flags.</summary>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    public async Task PaddingSharesBlockRegistrationAndNativeMetadata()
    {
        await Assert.That(TextBlock.PaddingProperty).IsSameReferenceAs(Block.PaddingProperty);
        await Assert.That(TextBlock.PaddingProperty.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(TextBlock.PaddingProperty.PropertyType).IsEqualTo(typeof(Thickness));
        await Assert.That(TextBlock.PaddingProperty.ReadOnly).IsFalse();
        foreach (var owner in new[] { typeof(Block), typeof(Paragraph), typeof(TextBlock) })
        {
            var metadata = (FrameworkPropertyMetadata)TextBlock.PaddingProperty.GetMetadata(owner);
            await Assert.That((Thickness)metadata.DefaultValue!).IsEqualTo(new());
            await Assert.That(metadata.AffectsMeasure).IsTrue();
            await Assert.That(metadata.AffectsRender).IsFalse();
            await Assert.That(metadata.AffectsArrange).IsFalse();
            await Assert.That(metadata.Inherits).IsFalse();
        }

        var target = new TextBlock();
        await Assert.That(target.Padding).IsEqualTo(new());
        await Assert.That(target.ReadLocalValue(TextBlock.PaddingProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(typeof(TextBlock).GetMethod("GetPadding")).IsNull();
        await Assert.That(typeof(TextBlock).GetMethod("SetPadding")).IsNull();
        var paragraph = new Paragraph { Padding = new(1) };
        await Assert.That(paragraph.Padding).IsEqualTo(new(1));
        await Assert.That(paragraph.GetValue(TextBlock.PaddingProperty)).IsEqualTo(new Thickness(1));
    }

    /// <summary>Accepts automatic components and the inclusive native range independently on every side.</summary>
    /// <param name="component">The requested inset component.</param>
    /// <param name="accepted">Whether native validation accepts it.</param>
    /// <returns>The asynchronous native assertions.</returns>
    [Test]
    [Arguments(0D, true)]
    [Arguments(-1D, false)]
    [Arguments(double.NaN, true)]
    [Arguments(double.PositiveInfinity, false)]
    [Arguments(double.NegativeInfinity, false)]
    [Arguments(1_000_000D, true)]
    [Arguments(1_000_001D, false)]
    public async Task PaddingComponentValidationMatchesNative(double component, bool accepted)
    {
        var candidates = new[]
        {
            new Thickness(component),
            new Thickness(component, 0, 0, 0),
            new Thickness(0, component, 0, 0),
            new Thickness(0, 0, component, 0),
            new Thickness(0, 0, 0, component),
        };
        foreach (var padding in candidates)
        {
            var target = new TextBlock();
            var rejected = false;
            try
            {
                target.Padding = padding;
            }
            catch (ArgumentException)
            {
                rejected = true;
            }

            await Assert.That(TextBlock.PaddingProperty.IsValidValue(padding)).IsEqualTo(accepted);
            await Assert.That(rejected).IsEqualTo(!accepted);
            await Assert.That(target.Padding).IsEqualTo(accepted ? padding : new());
        }
    }
}
