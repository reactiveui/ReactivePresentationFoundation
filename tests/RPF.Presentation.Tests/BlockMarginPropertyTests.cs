// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks standalone block margin admission independently of document styles and layout.</summary>
public sealed class BlockMarginPropertyTests
{
    /// <summary>The number of independent margin components.</summary>
    private const int ComponentCount = 4;

    /// <summary>The right component position in a thickness.</summary>
    private const int RightComponent = 2;

    /// <summary>The bottom component position in a thickness.</summary>
    private const int BottomComponent = 3;

    /// <summary>The inclusive native component maximum.</summary>
    private const double MaximumMargin = 1_000_000D;

    /// <summary>The accepted value retained after a rejected request.</summary>
    private const double PreviousMargin = 7D;

    /// <summary>The distinct right component used by the clear-value test.</summary>
    private const double RightMargin = 2D;

    /// <summary>The distinct bottom component used by the clear-value test.</summary>
    private const double BottomMargin = 3D;

    /// <summary>Gets independent accepted and rejected requests for all four margin components.</summary>
    /// <returns>The component index, requested value and native acceptance.</returns>
    public static IEnumerable<(int Side, double Value, bool Accepted)> ComponentCases()
    {
        foreach (var side in Enumerable.Range(0, ComponentCount))
        {
            foreach (var value in new[] { double.NaN, 0D, 1D, MaximumMargin })
            {
                yield return (side, value, true);
            }

            foreach (var value in new[] { -1D, double.NegativeInfinity, double.PositiveInfinity, Math.BitIncrement(MaximumMargin) })
            {
                yield return (side, value, false);
            }
        }
    }

    /// <summary>Checks the standalone API, dependency-property identity and exact metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MatchesNativeMetadataAndStandaloneDefault()
    {
        var property = Block.MarginProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Block));
        var member = typeof(Block).GetProperty(nameof(Block.Margin), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        var field = typeof(Block).GetField(nameof(Block.MarginProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)!;
        await Assert.That(member.PropertyType).IsEqualTo(typeof(Thickness));
        await Assert.That(member.GetMethod!.IsVirtual).IsFalse();
        await Assert.That(member.SetMethod!.IsVirtual).IsFalse();
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Thickness));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(ReferenceEquals(property, FrameworkElement.MarginProperty)).IsFalse();
        await Assert.That(metadata.DefaultValue).IsEqualTo((object)default(Thickness));
        await Assert.That(metadata.AffectsMeasure).IsTrue();
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsRender).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.SubPropertiesDoNotAffectRender).IsFalse();
        await Assert.That(new Paragraph().Margin).IsEqualTo(default(Thickness));
        await Assert.That(new Section().Margin).IsEqualTo(default(Thickness));
    }

    /// <summary>Checks all components without allowing one accepted component to hide an invalid neighbor.</summary>
    /// <param name="side">The independently changed component.</param>
    /// <param name="value">The requested component value.</param>
    /// <param name="accepted">Whether native validation accepts the request.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(ComponentCases))]
    public async Task ValidatesEachComponent(int side, double value, bool accepted)
    {
        Paragraph paragraph = new() { Margin = new(PreviousMargin) };
        var components = new double[ComponentCount];
        components[side] = value;
        var requested = new Thickness(components[0], components[1], components[RightComponent], components[BottomComponent]);
        if (accepted)
        {
            paragraph.Margin = requested;
            await Assert.That(paragraph.Margin).IsEqualTo(requested);
            await Assert.That(paragraph.ReadLocalValue(Block.MarginProperty)).IsEqualTo((object)requested);
            return;
        }

        var failure = await Assert.That(() => paragraph.Margin = requested).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(paragraph.Margin).IsEqualTo(new(PreviousMargin));
        await Assert.That(paragraph.ReadLocalValue(Block.MarginProperty)).IsEqualTo((object)new Thickness(PreviousMargin));
    }

    /// <summary>Clears a standalone local margin to its registered zero default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearsStandaloneLocalValue()
    {
        Paragraph paragraph = new() { Margin = new(double.NaN, 1D, RightMargin, BottomMargin) };
        paragraph.ClearValue(Block.MarginProperty);
        await Assert.That(paragraph.Margin).IsEqualTo(default(Thickness));
        await Assert.That(paragraph.ReadLocalValue(Block.MarginProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}
