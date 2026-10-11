// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks native block border preferences independently of border rendering.</summary>
public sealed class BlockBorderPropertyTests
{
    /// <summary>The number of independent edge components.</summary>
    private const int EdgeCount = 4;

    /// <summary>The right edge component index.</summary>
    private const int RightEdge = 2;

    /// <summary>The bottom edge component index.</summary>
    private const int BottomEdge = 3;

    /// <summary>The inclusive native edge limit.</summary>
    private const double MaximumThickness = 1_000_000D;

    /// <summary>The accepted thickness preserved after rejection.</summary>
    private const double PreviousThickness = 7D;

    /// <summary>Gets independent native accepted and rejected edge requests.</summary>
    /// <returns>The edge index, value and expected acceptance.</returns>
    public static IEnumerable<(int Edge, double Value, bool Accepted)> EdgeCases()
    {
        foreach (var edge in Enumerable.Range(0, EdgeCount))
        {
            foreach (var value in new[] { 0D, 1D, MaximumThickness })
            {
                yield return (edge, value, true);
            }

            foreach (var value in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity, -1D, Math.BitIncrement(MaximumThickness) })
            {
                yield return (edge, value, false);
            }
        }
    }

    /// <summary>Checks native ownership, defaults and layout metadata.</summary>
    /// <param name="brush">Whether to inspect the brush rather than edge thickness.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MatchesNativeMetadata(bool brush)
    {
        var property = brush ? Block.BorderBrushProperty : Block.BorderThicknessProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Block));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(Block));
        await Assert.That(property.PropertyType).IsEqualTo(brush ? typeof(Brush) : typeof(Thickness));
        await Assert.That(property.ReadOnly).IsFalse();
        await Assert.That(metadata.DefaultValue).IsEqualTo(brush ? null : (object)default(Thickness));
        await Assert.That(metadata.AffectsMeasure).IsEqualTo(!brush);
        await Assert.That(metadata.AffectsRender).IsEqualTo(brush);
        await Assert.That(metadata.AffectsArrange).IsFalse();
        await Assert.That(metadata.AffectsParentMeasure).IsFalse();
        await Assert.That(metadata.AffectsParentArrange).IsFalse();
        await Assert.That(metadata.Inherits).IsFalse();
        await Assert.That(metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.SubPropertiesDoNotAffectRender).IsFalse();
        await Assert.That(new Paragraph().BorderThickness).IsEqualTo(default(Thickness));
        await Assert.That(new Paragraph().BorderBrush).IsNull();
    }

    /// <summary>Checks each component without accepting automatic or nonfinite edges.</summary>
    /// <param name="edge">The independently changed edge.</param>
    /// <param name="value">The proposed edge thickness.</param>
    /// <param name="accepted">Whether native validation accepts the request.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [MethodDataSource(nameof(EdgeCases))]
    public async Task ValidatesEachEdge(int edge, double value, bool accepted)
    {
        Paragraph paragraph = new() { BorderThickness = new(PreviousThickness) };
        var components = new double[EdgeCount];
        components[edge] = value;
        var requested = new Thickness(components[0], components[1], components[RightEdge], components[BottomEdge]);
        if (accepted)
        {
            paragraph.BorderThickness = requested;
            await Assert.That(paragraph.BorderThickness).IsEqualTo(requested);
            await Assert.That(paragraph.ReadLocalValue(Block.BorderThicknessProperty)).IsEqualTo((object)requested);
            return;
        }

        var failure = await Assert.That(() => paragraph.BorderThickness = requested).Throws<ArgumentException>();
        ArgumentNullException.ThrowIfNull(failure);
        await Assert.That(failure.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsNull();
        await Assert.That(paragraph.BorderThickness).IsEqualTo(new(PreviousThickness));
        await Assert.That(paragraph.ReadLocalValue(Block.BorderThicknessProperty)).IsEqualTo((object)new Thickness(PreviousThickness));
    }

    /// <summary>Preserves the assigned mutable brush identity and accepts an explicit null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainsMutableBrushAndAcceptsNull()
    {
        SolidColorBrush brush = new(Colors.Red);
        Paragraph paragraph = new() { BorderBrush = brush };
        await Assert.That(paragraph.BorderBrush).IsSameReferenceAs(brush);
        await Assert.That(brush.IsFrozen).IsFalse();
        brush.Color = Colors.Blue;
        await Assert.That(((SolidColorBrush)paragraph.BorderBrush!).Color).IsEqualTo(Colors.Blue);
        paragraph.BorderBrush = null;
        await Assert.That(paragraph.BorderBrush).IsNull();
        await Assert.That(paragraph.ReadLocalValue(Block.BorderBrushProperty)).IsNull();
        paragraph.ClearValue(Block.BorderBrushProperty);
        await Assert.That(paragraph.ReadLocalValue(Block.BorderBrushProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }
}
