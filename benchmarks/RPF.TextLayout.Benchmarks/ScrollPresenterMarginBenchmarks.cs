// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures pixel scrolling of a panel with the showcase's content margin.</summary>
public class ScrollPresenterMarginBenchmarks
{
    /// <summary>The margin around the scrolling content.</summary>
    private const double Margin = 16;

    /// <summary>The height of each child in the panel.</summary>
    private const double ChildHeight = 30;

    /// <summary>The alternate scroll position.</summary>
    private const double ScrollOffset = 200;

    /// <summary>The allowed rounding error in the applied scroll offset.</summary>
    private const double OffsetTolerance = 0.001;

    /// <summary>The available viewport.</summary>
    private static readonly Size Viewport = new(640, 440);

    /// <summary>The viewer under measurement.</summary>
    private ScrollViewer _viewer = null!;

    /// <summary>Whether the next operation scrolls away from the origin.</summary>
    private bool _away;

    /// <summary>Gets or sets the number of vertically stacked children.</summary>
    [Params(32, 256)]
    public int ChildCount { get; set; }

    /// <summary>Creates the scrolling content outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var panel = new StackPanel { Margin = new(Margin) };
        for (var index = 0; index < ChildCount; index++)
        {
            _ = panel.Children.Add(new Border { Height = ChildHeight });
        }

        _viewer = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        _viewer.Measure(Viewport);
        _viewer.Arrange(new(Viewport));
        _viewer.UpdateLayout();
        _viewer.ScrollToVerticalOffset(ScrollOffset);
        _viewer.UpdateLayout();
        if (Math.Abs(_viewer.VerticalOffset - ScrollOffset) > OffsetTolerance)
        {
            throw new InvalidOperationException("The benchmark viewer did not scroll.");
        }

        _viewer.ScrollToHome();
        _viewer.UpdateLayout();
    }

    /// <summary>Moves the pixel viewport and performs the resulting layout.</summary>
    /// <returns>The applied vertical offset.</returns>
    [Benchmark]
    public double Scroll()
    {
        _away = !_away;
        _viewer.ScrollToVerticalOffset(_away ? ScrollOffset : 0);
        _viewer.UpdateLayout();
        return _viewer.VerticalOffset;
    }
}
