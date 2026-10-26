// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the single-row tab header layout.</summary>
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
