// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies native DockPanel measurement and arrangement behavior.</summary>
public sealed class DockPanelLayoutTests
{
    /// <summary>The origin coordinate.</summary>
    private const double Origin = 0;

    /// <summary>The divisor for centering a child in an available extent.</summary>
    private const double HalfDivisor = 2;

    /// <summary>The size used by the final filler child in direction cases.</summary>
    private const double FillChildExtent = 1;

    /// <summary>An undefined dock enum value.</summary>
    private const int UndefinedDockValue = 4;

    /// <summary>The index of an observed property's initial value.</summary>
    private const int InitialObservedValueIndex = 0;

    /// <summary>The index of an observed property's changed value.</summary>
    private const int ChangedObservedValueIndex = 1;

    /// <summary>The number of distinct values expected from each observation.</summary>
    private const int DistinctObservedValueCount = 2;

    /// <summary>The panel width used by the layout cases.</summary>
    private const double PanelWidth = 100;

    /// <summary>The panel height used by the layout cases.</summary>
    private const double PanelHeight = 80;

    /// <summary>The left child width.</summary>
    private const double LeftWidth = 20;

    /// <summary>The left child height.</summary>
    private const double LeftHeight = 10;

    /// <summary>The top child width.</summary>
    private const double TopWidth = 30;

    /// <summary>The top child height.</summary>
    private const double TopHeight = 15;

    /// <summary>The right child width.</summary>
    private const double RightWidth = 25;

    /// <summary>The right child height.</summary>
    private const double RightHeight = 20;

    /// <summary>The expected desired width of the measured dock sequence.</summary>
    private const double DesiredWidth = 50;

    /// <summary>The expected desired height of the measured dock sequence.</summary>
    private const double DesiredHeight = 35;

    /// <summary>The expected vertical coordinate of the left docked child.</summary>
    private const double LeftChildY = (PanelHeight - LeftHeight) / HalfDivisor;

    /// <summary>The expected horizontal coordinate of the top docked child.</summary>
    private const double TopChildX = LeftWidth + ((PanelWidth - LeftWidth - TopWidth) / HalfDivisor);

    /// <summary>The expected horizontal coordinate of the right docked child.</summary>
    private const double RightChildX = PanelWidth - RightWidth;

    /// <summary>The expected vertical coordinate of the right docked child when last.</summary>
    private const double RightChildY = TopHeight + ((PanelHeight - TopHeight - RightHeight) / HalfDivisor);

    /// <summary>The expected horizontal coordinate of a centered right docked child.</summary>
    private const double CenteredRightChildX = (PanelWidth - RightWidth) / HalfDivisor;

    /// <summary>The expected vertical coordinate of a centered right docked child.</summary>
    private const double CenteredRightChildY = (PanelHeight - RightHeight) / HalfDivisor;

    /// <summary>The expected horizontal coordinate of a centered bottom docked child.</summary>
    private const double CenteredBottomChildX = (PanelWidth - RightWidth) / HalfDivisor;

    /// <summary>The expected vertical coordinate of a bottom docked child.</summary>
    private const double BottomChildY = PanelHeight - RightHeight;

    /// <summary>The margin on the left side of the margin test.</summary>
    private const double MarginLeft = 2;

    /// <summary>The margin on the top side of the margin test.</summary>
    private const double MarginTop = 3;

    /// <summary>The margin on the right side of the margin test.</summary>
    private const double MarginRight = 4;

    /// <summary>The margin on the bottom side of the margin test.</summary>
    private const double MarginBottom = 5;

    /// <summary>The total horizontal margin.</summary>
    private const double TotalHorizontalMargin = MarginLeft + MarginRight;

    /// <summary>The total vertical margin.</summary>
    private const double TotalVerticalMargin = MarginTop + MarginBottom;

    /// <summary>Verifies the default last child fills the remaining space after ordered docks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LastChildFillsRemainingSpaceAfterOrderedDocks()
    {
        var panel = CreateSamplePanel(lastChildFill: true, out var left, out var top, out var right);
        panel.Measure(new(PanelWidth, PanelHeight));

        panel.Arrange(new(0, 0, PanelWidth, PanelHeight));

        await Assert.That(panel.LastChildFill).IsTrue();
        await Assert.That(panel.DesiredSize).IsEqualTo(new(DesiredWidth, DesiredHeight));
        await Assert.That(left.Bounds).IsEqualTo(new(Origin, LeftChildY, LeftWidth, LeftHeight));
        await Assert.That(top.Bounds).IsEqualTo(new(TopChildX, Origin, TopWidth, TopHeight));
        await Assert.That(right.Bounds).IsEqualTo(new(LeftWidth + ((PanelWidth - LeftWidth - RightWidth) / HalfDivisor), RightChildY, RightWidth, RightHeight));
    }

    /// <summary>Verifies disabling last-child fill docks the final child at its requested side.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledLastChildFillDocksTheFinalChild()
    {
        var panel = CreateSamplePanel(lastChildFill: false, out _, out _, out var right);
        panel.Measure(new(PanelWidth, PanelHeight));

        panel.Arrange(new(0, 0, PanelWidth, PanelHeight));

        await Assert.That(right.Bounds).IsEqualTo(new(RightChildX, RightChildY, RightWidth, RightHeight));
    }

    /// <summary>Verifies all four dock directions consume the corresponding edge.</summary>
    /// <param name="dock">The edge consumed by the first child.</param>
    /// <param name="expectedX">The expected horizontal child coordinate.</param>
    /// <param name="expectedY">The expected vertical child coordinate.</param>
    /// <param name="expectedWidth">The expected child width.</param>
    /// <param name="expectedHeight">The expected child height.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Dock.Left, Origin, LeftChildY, LeftWidth, LeftHeight)]
    [Arguments(Dock.Top, (PanelWidth - TopWidth) / HalfDivisor, Origin, TopWidth, TopHeight)]
    [Arguments(Dock.Right, RightChildX, CenteredRightChildY, RightWidth, RightHeight)]
    [Arguments(Dock.Bottom, CenteredBottomChildX, BottomChildY, RightWidth, RightHeight)]
    public async Task DockDirectionConsumesItsEdge(Dock dock, double expectedX, double expectedY, double expectedWidth, double expectedHeight)
    {
        var panel = new DockPanel();
        var child = new LayoutElement(new(expectedWidth, expectedHeight));
        var fill = new LayoutElement(new(FillChildExtent, FillChildExtent));
        DockPanel.SetDock(child, dock);
        _ = panel.Children.Add(child);
        _ = panel.Children.Add(fill);
        panel.Measure(new(PanelWidth, PanelHeight));

        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));

        await Assert.That(child.Bounds).IsEqualTo(new(expectedX, expectedY, expectedWidth, expectedHeight));
    }

    /// <summary>Verifies invalid dock values are rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DockValueRejectsUndefinedEnum()
    {
        var child = new LayoutElement(new(LeftWidth, LeftHeight));
        await Assert.That(() => DockPanel.SetDock(child, (Dock)UndefinedDockValue)).Throws<ArgumentException>();
    }

    /// <summary>Verifies dock and fill changes invalidate the affected layout pass.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DockAndLastChildFillChangesInvalidateLayout()
    {
        var panel = new DockPanel();
        var first = new LayoutElement(new(LeftWidth, LeftHeight));
        var last = new LayoutElement(new(TopWidth, TopHeight));
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(last);
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));

        DockPanel.SetDock(first, Dock.Right);
        await Assert.That(panel.IsMeasureValid).IsFalse();
        panel.Measure(new(PanelWidth, PanelHeight));
        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));
        await Assert.That(panel.IsMeasureValid).IsTrue();
        panel.LastChildFill = false;

        await Assert.That(panel.IsArrangeValid).IsFalse();
        await Assert.That(panel.IsMeasureValid).IsTrue();
    }

    /// <summary>Verifies child margins contribute to the desired size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildMarginsContributeToDesiredSize()
    {
        var panel = new DockPanel();
        var child = new LayoutElement(new(LeftWidth, LeftHeight))
        {
            Margin = new(MarginLeft, MarginTop, MarginRight, MarginBottom)
        };
        _ = panel.Children.Add(child);

        panel.Measure(new(PanelWidth, PanelHeight));

        await Assert.That(panel.DesiredSize).IsEqualTo(new(LeftWidth + TotalHorizontalMargin, LeftHeight + TotalVerticalMargin));
    }

    /// <summary>Verifies changing child order changes which edge is consumed first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildOrderDeterminesDockConsumptionOrder()
    {
        var panel = new DockPanel { LastChildFill = false };
        var left = new LayoutElement(new(LeftWidth, LeftHeight));
        var top = new LayoutElement(new(TopWidth, TopHeight));
        DockPanel.SetDock(left, Dock.Left);
        DockPanel.SetDock(top, Dock.Top);
        _ = panel.Children.Add(top);
        _ = panel.Children.Add(left);
        panel.Measure(new(PanelWidth, PanelHeight));

        panel.Arrange(new(Origin, Origin, PanelWidth, PanelHeight));

        await Assert.That(top.Bounds).IsEqualTo(new((PanelWidth - TopWidth) / HalfDivisor, Origin, TopWidth, TopHeight));
        await Assert.That(left.Bounds).IsEqualTo(new(Origin, TopHeight + ((PanelHeight - TopHeight - LeftHeight) / HalfDivisor), LeftWidth, LeftHeight));
    }

    /// <summary>Verifies Dock and LastChildFill observations publish their defaults and changes once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DockPropertyObservationsPublishDistinctChanges()
    {
        var panel = new DockPanel();
        var child = new LayoutElement(new(LeftWidth, LeftHeight));
        var fillValues = new List<object?>();
        var dockValues = new List<object?>();
        using var fillSubscription = panel.ObserveValue(DockPanel.LastChildFillProperty).Subscribe(new Observer<object?>(fillValues.Add));
        using var dockSubscription = child.ObserveValue(DockPanel.DockProperty).Subscribe(new Observer<object?>(dockValues.Add));

        panel.LastChildFill = false;
        panel.LastChildFill = false;
        DockPanel.SetDock(child, Dock.Right);
        DockPanel.SetDock(child, Dock.Right);

        await Assert.That(fillValues.Count).IsEqualTo(DistinctObservedValueCount);
        await Assert.That((bool)fillValues[InitialObservedValueIndex]!).IsTrue();
        await Assert.That((bool)fillValues[ChangedObservedValueIndex]!).IsFalse();
        await Assert.That(dockValues.Count).IsEqualTo(DistinctObservedValueCount);
        await Assert.That(dockValues[InitialObservedValueIndex]).IsEqualTo(Dock.Left);
        await Assert.That(dockValues[ChangedObservedValueIndex]).IsEqualTo(Dock.Right);
    }

    /// <summary>Creates the native probe's left-top-right child sequence.</summary>
    /// <param name="lastChildFill">Whether the final child fills remaining space.</param>
    /// <param name="left">Receives the left child.</param>
    /// <param name="top">Receives the top child.</param>
    /// <param name="right">Receives the right child.</param>
    /// <returns>The configured panel.</returns>
    private static DockPanel CreateSamplePanel(bool lastChildFill, out LayoutElement left, out LayoutElement top, out LayoutElement right)
    {
        var panel = new DockPanel { LastChildFill = lastChildFill };
        left = new(new(LeftWidth, LeftHeight));
        top = new(new(TopWidth, TopHeight));
        right = new(new(RightWidth, RightHeight));
        DockPanel.SetDock(top, Dock.Top);
        DockPanel.SetDock(right, Dock.Right);
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(top);
        _ = panel.Children.Add(right);
        return panel;
    }

    /// <summary>Provides a deterministic desired size.</summary>
    private sealed class LayoutElement : FrameworkElement
    {
        /// <summary>The configured natural desired size.</summary>
        private readonly Size _desiredSize;

        /// <summary>Initializes a new instance of the <see cref="LayoutElement"/> class.</summary>
        /// <param name="desiredSize">The configured child size.</param>
        public LayoutElement(Size desiredSize)
        {
            _desiredSize = desiredSize;
            Width = desiredSize.Width;
            Height = desiredSize.Height;
        }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => _desiredSize;
    }
}
