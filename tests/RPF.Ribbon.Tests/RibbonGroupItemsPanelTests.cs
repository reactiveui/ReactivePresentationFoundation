// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that lays out the controls of a ribbon group in columns.</summary>
public sealed class RibbonGroupItemsPanelTests
{
    /// <summary>The width the panel is laid out in.</summary>
    private const double AvailableWidth = 200;

    /// <summary>The height the panel is laid out in, which holds two rows of controls.</summary>
    private const double AvailableHeight = 50;

    /// <summary>The height of a control.</summary>
    private const double ControlHeight = 20;

    /// <summary>The width of the first control.</summary>
    private const double FirstWidth = 40;

    /// <summary>The width of the second control.</summary>
    private const double SecondWidth = 30;

    /// <summary>The width of the third control.</summary>
    private const double ThirdWidth = 50;

    /// <summary>The smallest width of a star sized control.</summary>
    private const double StarMinWidth = 10;

    /// <summary>The largest width of a star sized control.</summary>
    private const double StarMaxWidth = 90;

    /// <summary>The width the layout allocates to a star sized column.</summary>
    private const double Allocated = 70;

    /// <summary>The number of times the panel registered with its manager.</summary>
    private const int Twice = 2;

    /// <summary>The number of rows of controls the tests lay out.</summary>
    private const int Rows = 2;

    /// <summary>The share of a star sized control.</summary>
    private const double Weight = 2;

    /// <summary>The height that holds all the controls of the tests with one column.</summary>
    private const double TallHeight = 100;

    /// <summary>Verifies the panel stacks controls in a column and starts the next column with the control that does not fit under the others.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LaysOutControlsInColumns()
    {
        var first = new Fixed(FirstWidth);
        var second = new Fixed(SecondWidth);
        var third = new Fixed(ThirdWidth);
        var panel = Create(first, second, third);

        panel.Measure(new(AvailableWidth, AvailableHeight));
        var desired = panel.DesiredSize;
        panel.Arrange(new(0, 0, AvailableWidth, AvailableHeight));
        var secondOffset = VisualTreeHelper.GetOffset(second);
        var thirdOffset = VisualTreeHelper.GetOffset(third);

        await Assert.That(desired).IsEqualTo(new(FirstWidth + ThirdWidth, ControlHeight * Rows));
        await Assert.That(VisualTreeHelper.GetOffset(first)).IsEqualTo(default);
        await Assert.That(secondOffset).IsEqualTo(new(0, ControlHeight));
        await Assert.That(thirdOffset).IsEqualTo(new(FirstWidth, 0));
        await Assert.That(panel.StarLayoutCombinations).IsEmpty();
        await Assert.That(panel.TargetElement).IsNull();
    }

    /// <summary>Verifies the share of a column with a star sized control is recorded, and the control measured with the smallest width of the column.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RecordsTheShareOfAColumnWithAStarSizedControl()
    {
        var fixedControl = new Fixed(FirstWidth);
        var star = CreateStar();
        var panel = Create(fixedControl, star);

        panel.Measure(new(AvailableWidth, TallHeight));
        var combination = OnlyCombination(panel);

        await Assert.That(combination.RequestedStarWeight).IsEqualTo(Weight);
        await Assert.That(combination.RequestedStarMinWidth).IsEqualTo(FirstWidth);
        await Assert.That(combination.RequestedStarMaxWidth).IsEqualTo(StarMaxWidth);
        await Assert.That(star.DesiredSize.Width).IsEqualTo(FirstWidth);
        await Assert.That(panel.DesiredSize).IsEqualTo(new(FirstWidth, ControlHeight * Rows));
    }

    /// <summary>Verifies the star layout pass of the manager measures and arranges star sized controls with the width allocated to their column.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GivesAStarSizedControlTheAllocatedWidth()
    {
        var fixedControl = new Fixed(FirstWidth);
        var star = CreateStar();
        var panel = Create(fixedControl, star);
        var manager = new StarManager { Child = panel };

        manager.Measure(new(AvailableWidth, TallHeight));
        var registered = manager.Registered;
        OnlyCombination(panel).AllocatedStarWidth = Allocated;
        manager.IsStarLayoutPass = true;
        panel.InvalidateMeasure();
        panel.Measure(new(AvailableWidth, TallHeight));
        manager.IsStarLayoutPass = false;
        panel.Arrange(new(0, 0, panel.DesiredSize.Width, TallHeight));

        await Assert.That(registered).IsEqualTo(1);
        await Assert.That(star.DesiredSize.Width).IsEqualTo(Allocated);
        await Assert.That(panel.DesiredSize.Width).IsEqualTo(Allocated);
        await Assert.That(star.RenderSize.Width).IsEqualTo(Allocated);
        await Assert.That(VisualTreeHelper.GetOffset(star)).IsEqualTo(new(0, ControlHeight));
        await Assert.That(fixedControl.RenderSize.Width).IsEqualTo(FirstWidth);
    }

    /// <summary>Verifies the panel asks its manager to measure again when a layout starts or the widths of the columns are allocated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AsksTheManagerToMeasureAgain()
    {
        var panel = Create(new Fixed(FirstWidth));
        var manager = new StarManager { Child = panel };
        manager.Measure(new(AvailableWidth, TallHeight));
        manager.Arrange(new(0, 0, AvailableWidth, TallHeight));
        var valid = manager.IsMeasureValid;

        panel.OnInitializeLayout();
        var afterInitialize = manager.IsMeasureValid;
        manager.Measure(new(AvailableWidth, TallHeight));
        panel.OnStarSizeAllocationCompleted();
        var afterAllocation = manager.IsMeasureValid;
        manager.Measure(new(AvailableWidth, TallHeight));
        manager.IsStarLayoutPass = true;
        panel.OnInitializeLayout();
        var inStarPass = manager.IsMeasureValid;

        await Assert.That(valid).IsTrue();
        await Assert.That(afterInitialize).IsFalse();
        await Assert.That(afterAllocation).IsFalse();
        await Assert.That(inStarPass).IsTrue();
    }

    /// <summary>Verifies the panel withdraws from its manager when it is unloaded, and registers again when it is measured.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WithdrawsFromTheManagerWhenUnloaded()
    {
        var panel = Create(new Fixed(FirstWidth));
        var manager = new StarManager { Child = panel };
        manager.Measure(new(AvailableWidth, TallHeight));

        panel.RaiseEvent(new(FrameworkElement.UnloadedEvent));
        var unregistered = manager.Unregistered;
        manager.InvalidateMeasure();
        panel.InvalidateMeasure();
        manager.Measure(new(AvailableWidth, TallHeight));

        await Assert.That(unregistered).IsEqualTo(1);
        await Assert.That(manager.Registered).IsEqualTo(Twice);
    }

    /// <summary>Gets the only share a panel recorded.</summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The share.</returns>
    private static StarLayoutInfo OnlyCombination(RibbonGroupItemsPanel panel)
    {
        StarLayoutInfo found = null!;
        foreach (var combination in panel.StarLayoutCombinations)
        {
            found = combination;
        }

        return found;
    }

    /// <summary>Creates a panel with children.</summary>
    /// <param name="children">The children.</param>
    /// <returns>The panel.</returns>
    private static RibbonGroupItemsPanel Create(params UIElement[] children)
    {
        var panel = new RibbonGroupItemsPanel();
        foreach (var child in children)
        {
            _ = panel.Children.Add(child);
        }

        return panel;
    }

    /// <summary>Creates a control that takes a share of the width left over.</summary>
    /// <returns>The control.</returns>
    private static Stretching CreateStar()
    {
        Stretching star = new() { MinWidth = StarMinWidth, MaxWidth = StarMaxWidth };
        RibbonControlService.SetControlSizeDefinition(star, new RibbonControlSizeDefinition { Width = new(Weight, RibbonControlLengthUnitType.Star) });
        return star;
    }

    /// <summary>A control that is as wide as it was told and as high as a control.</summary>
    private sealed class Fixed : FrameworkElement
    {
        /// <summary>The width of the control.</summary>
        private readonly double _width;

        /// <summary>Initializes a new instance of the <see cref="Fixed"/> class.</summary>
        /// <param name="width">The width.</param>
        public Fixed(double width) => _width = width;

        /// <summary>Asks for the width and the height of a control.</summary>
        /// <param name="availableSize">The space offered.</param>
        /// <returns>The size.</returns>
        protected override Size MeasureOverride(Size availableSize) => new(_width, ControlHeight);
    }

    /// <summary>A control that is as wide as the space it is offered.</summary>
    private sealed class Stretching : FrameworkElement
    {
        /// <summary>Asks for the width offered and the height of a control.</summary>
        /// <param name="availableSize">The space offered.</param>
        /// <returns>The size.</returns>
        protected override Size MeasureOverride(Size availableSize) => new(double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width, ControlHeight);
    }

    /// <summary>An element that manages the star layout of the panel it hosts.</summary>
    private sealed class StarManager : Decorator, ISupportStarLayout
    {
        /// <summary>Gets or sets a value indicating whether the manager is in its star layout pass.</summary>
        public bool IsStarLayoutPass { get; set; }

        /// <summary>Gets the number of providers that registered.</summary>
        public int Registered { get; private set; }

        /// <summary>Gets the number of providers that were unregistered.</summary>
        public int Unregistered { get; private set; }

        /// <summary>Counts a registration.</summary>
        /// <param name="starLayoutInfoProvider">The provider.</param>
        public void RegisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider) => Registered++;

        /// <summary>Counts an unregistration.</summary>
        /// <param name="starLayoutInfoProvider">The provider.</param>
        public void UnregisterStarLayoutProvider(IProvideStarLayoutInfoBase starLayoutInfoProvider) => Unregistered++;
    }
}
