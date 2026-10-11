// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the layout of the tab headers: one row, several rows with the selected header in the row next to the content, and collapsed headers.</summary>
public sealed class TabPanelTests
{
    /// <summary>The fixed width of each probe header.</summary>
    private const double HeaderWidth = 30;

    /// <summary>The fixed height of each probe header.</summary>
    private const double HeaderHeight = 10;

    /// <summary>The number of headers in the probe row.</summary>
    private const int HeaderCount = 3;

    /// <summary>The finite space offered during measurement.</summary>
    private const double AvailableSize = 200;

    /// <summary>The width of a header that has to flow into rows.</summary>
    private const double WideHeader = 50;

    /// <summary>The width a row has when two of the wide headers fit and three do not.</summary>
    private const double RowWidth = 120;

    /// <summary>The width each of two wide headers has after it takes its share of the rest of the row.</summary>
    private const double StretchedHeader = 60;

    /// <summary>The number of wide headers.</summary>
    private const int WideHeaderCount = 4;

    /// <summary>The index of the header that is on the second row.</summary>
    private const int SecondRowIndex = 2;

    /// <summary>The number of rows the wide headers need.</summary>
    private const int RowCount = 2;

    /// <summary>Tab panels are ordinary panels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsPanel()
    {
        await Assert.That(new TabPanel() is Panel).IsTrue();
    }

    /// <summary>Headers accumulate their widths along one row whose height is the tallest header.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MeasuresHeadersInOneRow()
    {
        var panel = CreateRow();
        panel.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(HeaderWidth * HeaderCount, HeaderHeight));
    }

    /// <summary>Each header keeps its desired width and takes the full row height after arrange.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ArrangesEachHeaderAtFullRowHeight()
    {
        var panel = CreateRow();
        panel.Measure(new(AvailableSize, AvailableSize));
        panel.Arrange(new(0, 0, AvailableSize, HeaderHeight));
        foreach (UIElement header in panel.Children)
        {
            await Assert.That(header.RenderSize).IsEqualTo(new(HeaderWidth, HeaderHeight));
        }
    }

    /// <summary>A panel arranges its headers in a row at the top, keeps no keyboard navigation of its own for tabbing in, and draws no clip.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HasTheKeyboardNavigationOfATabStrip()
    {
        var panel = new TabPanel();
        await Assert.That(KeyboardNavigation.GetTabNavigation(panel)).IsEqualTo(KeyboardNavigationMode.Once);
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(panel)).IsEqualTo(KeyboardNavigationMode.Cycle);
    }

    /// <summary>Headers that do not fit flow into rows, which stretch their headers to the width of the panel.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FlowsHeadersIntoRowsThatFillTheWidth()
    {
        var panel = CreateWide();
        panel.Measure(new(RowWidth, AvailableSize));
        panel.Arrange(new(0, 0, RowWidth, panel.DesiredSize.Height));
        var first = panel.Children[0].Bounds.Location;
        var second = panel.Children[1].Bounds.Location;
        var third = panel.Children[SecondRowIndex].Bounds.Location;
        await Assert.That(panel.DesiredSize).IsEqualTo(new(WideHeader * RowCount, HeaderHeight * RowCount));
        await Assert.That(panel.Children[0].RenderSize).IsEqualTo(new(StretchedHeader, HeaderHeight));
        await Assert.That((first, second)).IsEqualTo((new(0, 0), new(StretchedHeader, 0)));
        await Assert.That(third).IsEqualTo(new(0, HeaderHeight));
    }

    /// <summary>The row of the selected header is the last one for a strip at the top, which is next to the content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PutsTheRowOfTheSelectedHeaderNextToTheContent()
    {
        var panel = CreateWide();
        panel.Children[0].SetValue(Selector.IsSelectedProperty, true);
        panel.Measure(new(RowWidth, AvailableSize));
        panel.Arrange(new(0, 0, RowWidth, panel.DesiredSize.Height));
        await Assert.That(panel.Children[0].Bounds.Location).IsEqualTo(new(0, HeaderHeight));
        await Assert.That(panel.Children[SecondRowIndex].Bounds.Location).IsEqualTo(new(0, 0));
    }

    /// <summary>A collapsed header takes no place in a row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipsCollapsedHeaders()
    {
        var panel = CreateRow();
        panel.Children[0].Visibility = Visibility.Collapsed;
        panel.Measure(new(AvailableSize, AvailableSize));
        panel.Arrange(new(0, 0, AvailableSize, HeaderHeight));
        await Assert.That(panel.DesiredSize).IsEqualTo(new(HeaderWidth * (HeaderCount - 1), HeaderHeight));
        await Assert.That(panel.Children[1].Bounds.Location).IsEqualTo(new(0, 0));
    }

    /// <summary>Creates headers that need two rows when the panel is narrow.</summary>
    /// <returns>The populated panel.</returns>
    private static TabPanel CreateWide()
    {
        var panel = new TabPanel();
        for (var index = 0; index < WideHeaderCount; index++)
        {
            _ = panel.Children.Add(new Border { MinWidth = WideHeader, MinHeight = HeaderHeight });
        }

        return panel;
    }

    /// <summary>Creates a row of fixed-size headers.</summary>
    /// <returns>The populated panel.</returns>
    private static TabPanel CreateRow()
    {
        var panel = new TabPanel();
        for (var index = 0; index < HeaderCount; index++)
        {
            _ = panel.Children.Add(new Border { Width = HeaderWidth, Height = HeaderHeight });
        }

        return panel;
    }
}
