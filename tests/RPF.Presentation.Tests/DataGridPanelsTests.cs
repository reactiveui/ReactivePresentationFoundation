// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the data grid panels and the calendar item.</summary>
public sealed class DataGridPanelsTests
{
    /// <summary>The width of a test child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The height of a test child.</summary>
    private const double ChildHeight = 10;

    /// <summary>The number of test children.</summary>
    private const int ChildCount = 2;

    /// <summary>Verifies the cells panel lays children out next to each other.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CellsPanelStacksChildrenHorizontally()
    {
        var panel = new DataGridCellsPanel();
        for (var index = 0; index < ChildCount; index++)
        {
            _ = panel.Children.Add(new Border { Width = ChildWidth, Height = ChildHeight });
        }

        panel.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        panel.Arrange(new(default, panel.DesiredSize));

        await Assert.That(panel.DesiredSize.Width).IsEqualTo(ChildWidth * ChildCount);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(ChildHeight);
        await Assert.That(VisualTreeHelper.GetOffset(panel.Children[1]).X).IsEqualTo(ChildWidth);
    }

    /// <summary>Verifies the rows presenter is a virtualizing stack panel that cleans up elements without errors.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RowsPresenterCleansUpValidElements()
    {
        var presenter = new Probe();
        var args = new CleanUpVirtualizedItemEventArgs("row", new Border());

        presenter.CleanUp(args);

        await Assert.That(args.Cancel).IsFalse();
        await Assert.That(presenter.CanHierarchicallyScrollAndVirtualize).IsTrue();
    }

    /// <summary>Verifies the calendar item exposes the day title resource key.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task CalendarItemExposesTheDayTitleKey()
    {
        var key = CalendarItem.DayTitleTemplateResourceKey;

        await Assert.That(key.ResourceId).IsEqualTo("DayTitleTemplate");
        await Assert.That(ReferenceEquals(key, CalendarItem.DayTitleTemplateResourceKey)).IsTrue();
    }

    /// <summary>Exposes the protected clean-up hook of the rows presenter.</summary>
    private sealed class Probe : DataGridRowsPresenter
    {
        /// <summary>Raises the clean-up hook.</summary>
        /// <param name="args">The event data.</param>
        public void CleanUp(CleanUpVirtualizedItemEventArgs args) => OnCleanUpVirtualizedItem(args);
    }
}
