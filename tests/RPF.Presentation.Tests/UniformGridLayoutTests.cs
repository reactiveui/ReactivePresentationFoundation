// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies native UniformGrid measurement and arrangement behavior.</summary>
public sealed class UniformGridLayoutTests
{
    /// <summary>The observed fixture value for FixedDimension.</summary>
    private const int FixedDimension = 2;

    /// <summary>The observed fixture value for OverflowChildIndex.</summary>
    private const int OverflowChildIndex = 3;

    /// <summary>The observed fixture value for LastSampleIndex.</summary>
    private const int LastSampleIndex = 4;

    /// <summary>The observed fixture value for SampleChildCount.</summary>
    private const int SampleChildCount = 5;

    /// <summary>The observed fixture value for BaseChildWidth.</summary>
    private const int BaseChildWidth = 10;

    /// <summary>The observed fixture value for BaseChildHeight.</summary>
    private const int BaseChildHeight = 20;

    /// <summary>The observed fixture value for TwoColumnDesiredWidth.</summary>
    private const int TwoColumnDesiredWidth = 28;

    /// <summary>The observed fixture value for ThreeRowCellHeight.</summary>
    private const int ThreeRowCellHeight = 30;

    /// <summary>The observed fixture value for ThreeColumnCellWidth.</summary>
    private const int ThreeColumnCellWidth = 40;

    /// <summary>The observed fixture value for ThreeColumnDesiredWidth.</summary>
    private const int ThreeColumnDesiredWidth = 42;

    /// <summary>The observed fixture value for TwoRowCellHeight.</summary>
    private const int TwoRowCellHeight = 45;

    /// <summary>The observed fixture value for TwoRowDesiredHeight.</summary>
    private const int TwoRowDesiredHeight = 48;

    /// <summary>The observed fixture value for TwoColumnCellWidth.</summary>
    private const int TwoColumnCellWidth = 60;

    /// <summary>The observed fixture value for ThreeRowDesiredHeight.</summary>
    private const int ThreeRowDesiredHeight = 72;

    /// <summary>The observed fixture value for LastColumnOffset.</summary>
    private const int LastColumnOffset = 80;

    /// <summary>The observed fixture value for CollapsedDesiredDimension.</summary>
    private const int CollapsedDesiredDimension = 100;

    /// <summary>The fixture's Origin value.</summary>
    private const double Origin = 0;

    /// <summary>The fixture's Zero value.</summary>
    private const int Zero = 0;

    /// <summary>The fixture's PanelWidth value.</summary>
    private const double PanelWidth = 120;

    /// <summary>The fixture's PanelHeight value.</summary>
    private const double PanelHeight = 90;

    /// <summary>Verifies automatic dimensions form a square grid and use uniform child cells.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutomaticDimensionsUseSquareGridAndUniformCells()
    {
        var panel = CreateSamplePanel();
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ThreeColumnDesiredWidth, ThreeRowDesiredHeight));
        await Assert.That(panel.Children[0].Bounds).IsEqualTo(new(Origin, Origin, ThreeColumnCellWidth, ThreeRowCellHeight));
        await Assert.That(panel.Children[1].Bounds).IsEqualTo(new(ThreeColumnCellWidth, Origin, ThreeColumnCellWidth, ThreeRowCellHeight));
        await Assert.That(panel.Children[LastSampleIndex].Bounds).IsEqualTo(new(ThreeColumnCellWidth, ThreeRowCellHeight, ThreeColumnCellWidth, ThreeRowCellHeight));
    }

    /// <summary>Verifies a fixed row count derives enough columns and honors the first column.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedRowsDeriveColumnsAfterFirstColumn()
    {
        var panel = CreateSamplePanel();
        panel.Rows = FixedDimension;
        panel.FirstColumn = 1;
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(ThreeColumnDesiredWidth, TwoRowDesiredHeight));
        await Assert.That(panel.FirstColumn).IsEqualTo(Zero);
        await Assert.That(panel.Children[0].Bounds).IsEqualTo(new(Origin, Origin, ThreeColumnCellWidth, TwoRowCellHeight));
        await Assert.That(panel.Children[1].Bounds).IsEqualTo(new(ThreeColumnCellWidth, Origin, ThreeColumnCellWidth, TwoRowCellHeight));
        await Assert.That(panel.Children[FixedDimension].Bounds).IsEqualTo(new(LastColumnOffset, Origin, ThreeColumnCellWidth, TwoRowCellHeight));
    }

    /// <summary>Verifies a fixed column count derives enough rows and reserves the first cell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedColumnsDeriveRowsAfterFirstColumn()
    {
        var panel = CreateSamplePanel();
        panel.Columns = FixedDimension;
        panel.FirstColumn = 1;
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(TwoColumnDesiredWidth, ThreeRowDesiredHeight));
        await Assert.That(panel.Children[0].Bounds).IsEqualTo(new(TwoColumnCellWidth, Origin, TwoColumnCellWidth, ThreeRowCellHeight));
        await Assert.That(panel.Children[1].Bounds).IsEqualTo(new(Origin, ThreeRowCellHeight, TwoColumnCellWidth, ThreeRowCellHeight));
        await Assert.That(panel.Children[LastSampleIndex].Bounds).IsEqualTo(new(TwoColumnCellWidth, TwoColumnCellWidth, TwoColumnCellWidth, ThreeRowCellHeight));
    }

    /// <summary>Verifies a fixed grid retains its requested desired rows when children overflow.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedDimensionsKeepRequestedDesiredSizeWhenChildrenOverflow()
    {
        var panel = CreateSamplePanel();
        panel.Rows = FixedDimension;
        panel.Columns = FixedDimension;
        panel.FirstColumn = 1;
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(TwoColumnDesiredWidth, TwoRowDesiredHeight));
        await Assert.That(panel.Children[0].Bounds).IsEqualTo(new(TwoColumnCellWidth, Origin, TwoColumnCellWidth, TwoRowCellHeight));
        await Assert.That(panel.Children[OverflowChildIndex].Bounds).IsEqualTo(new(Origin, PanelHeight, TwoColumnCellWidth, TwoRowCellHeight));
    }

    /// <summary>Verifies collapsed children are measured and arranged without advancing the cell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedChildDoesNotConsumeCellWhileHiddenChildDoes()
    {
        var panel = new UniformGrid
        {
            Columns = FixedDimension,
            FirstColumn = 1
        };
        var first = new LayoutElement(new(BaseChildWidth, BaseChildHeight));
        var collapsed = new LayoutElement(new(CollapsedDesiredDimension, CollapsedDesiredDimension))
        {
            Visibility = Visibility.Collapsed
        };
        var second = new LayoutElement(new(ThreeRowCellHeight, ThreeColumnCellWidth))
        {
            Visibility = Visibility.Hidden
        };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(collapsed);
        _ = panel.Children.Add(second);
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(TwoColumnCellWidth, LastColumnOffset));
        await Assert.That(first.Bounds).IsEqualTo(new(TwoColumnCellWidth, Origin, TwoColumnCellWidth, TwoRowCellHeight));
        await Assert.That(second.Bounds).IsEqualTo(new(Origin, TwoRowCellHeight, TwoColumnCellWidth, TwoRowCellHeight));
        await Assert.That(collapsed.Bounds).IsEqualTo(new(Origin, TwoRowCellHeight, TwoColumnCellWidth, TwoRowCellHeight));
    }

    /// <summary>Verifies first-column values outside an automatic column count reset to zero.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FirstColumnOutsideAutomaticColumnCountResetsToZero()
    {
        var panel = new UniformGrid
        {
            FirstColumn = 1
        };
        _ = panel.Children.Add(new LayoutElement(new(BaseChildWidth, BaseChildHeight)));
        panel.Measure(new(PanelWidth, PanelHeight));
        await Assert.That(panel.FirstColumn).IsEqualTo(Zero);
    }

    /// <summary>Verifies dimension properties reject negative values and invalidate the appropriate pass.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DimensionsValidateAndPropertyChangesInvalidateLayout()
    {
        var panel = new UniformGrid();
        panel.Measure(new(PanelWidth, PanelHeight));
        await Assert.That(() => panel.Rows = -1).Throws<ArgumentException>();
        await Assert.That(() => panel.Columns = -1).Throws<ArgumentException>();
        await Assert.That(() => panel.FirstColumn = -1).Throws<ArgumentException>();
        panel.Rows = FixedDimension;
        await Assert.That(panel.IsMeasureValid).IsFalse();
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        panel.FirstColumn = 1;
        await Assert.That(panel.IsMeasureValid).IsFalse();
    }

    /// <summary>Verifies a repeated constraint uses cached child measurements until a property changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RepeatedMeasurementCachesChildrenAndPropertyChangeInvalidatesCache()
    {
        var panel = new UniformGrid
        {
            Columns = FixedDimension
        };
        var child = new LayoutElement(new(BaseChildWidth, BaseChildHeight));
        _ = panel.Children.Add(child);
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Measure(new(PanelWidth, PanelHeight));
        await Assert.That(child.MeasureCount).IsEqualTo(1);
        panel.Columns = 1;
        panel.Measure(new(PanelWidth, PanelHeight));
        await Assert.That(child.MeasureCount).IsEqualTo(FixedDimension);
    }

    /// <summary>Creates the five children used in the native layout probe.</summary>
    /// <returns>The populated panel.</returns>
    private static UniformGrid CreateSamplePanel()
    {
        var panel = new UniformGrid();
        for (var index = 0; index < SampleChildCount; index++)
        {
            _ = panel.Children.Add(new LayoutElement(new(BaseChildWidth + index, BaseChildHeight + index)));
        }

        return panel;
    }

    /// <summary>Provides a deterministic desired size and counts measure calls.</summary>
    /// <param name = "desiredSize">The configured child size.</param>
    private sealed class LayoutElement(Size desiredSize) : UIElement
    {
        /// <summary>Gets the number of times this element was measured.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Measures the element using its configured desired size.</summary>
        /// <param name = "availableSize">The available layout space.</param>
        /// <returns>The configured desired size.</returns>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureCount++;
            return desiredSize;
        }
    }
}
