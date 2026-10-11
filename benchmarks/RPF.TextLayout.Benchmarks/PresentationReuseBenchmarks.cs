// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Exercises the repeated shaping and recycling paths used by a live list.</summary>
public class PresentationReuseBenchmarks
{
    /// <summary>The number of items assigned to the virtualizing list.</summary>
    private const int ItemCount = 10_000;

    /// <summary>The length of one row.</summary>
    private const double RowHeight = 22;

    /// <summary>The logical scroll offset used to leave the initial realized range.</summary>
    private const int DistantOffset = 400;

    /// <summary>The maximum rounding error tolerated in the logical scroll offset.</summary>
    private const double OffsetTolerance = 0.001;

    /// <summary>The repeated label's layout font size.</summary>
    private const double LabelSize = 14;

    /// <summary>The template viewport.</summary>
    private static readonly Size Viewport = new(640, 440);

    /// <summary>The font used to measure and shape a repeated label.</summary>
    private static readonly Typeface LabelTypeface = new("sans-serif");

    /// <summary>The standard measurement and shaping entry point.</summary>
    private readonly SkiaTextMeasurer _measurer = new();

    /// <summary>The list whose containers are moved between viewport ranges.</summary>
    private ListBox? _list;

    /// <summary>The list template's logical scroll viewer.</summary>
    private ScrollViewer? _viewer;

    /// <summary>The next offset requested by the scrolling workload.</summary>
    private bool _scrollAway = true;

    /// <summary>Realizes the first viewport of a scrollable virtualizing list.</summary>
    [GlobalSetup(Target = nameof(RecycleListViewport))]
    public void SetupList()
    {
        var items = new string[ItemCount];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = $"Station {index}";
        }

        _viewer = new ScrollViewer
        {
            CanContentScroll = true,
            Content = new ItemsPresenter(),
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
        };
        _list = new ListBox
        {
            ItemsSource = items,
            ItemTemplate = new() { Factory = static _ => new Border { Height = RowHeight } },
            Template = new(typeof(ListBox)) { Factory = _ => _viewer },
        };
        VirtualizingPanel.SetVirtualizationMode(_list, VirtualizationMode.Recycling);
        LayoutList();
        if (_list.ItemContainerGenerator.ContainerFromIndex(0) is null || _list.ItemContainerGenerator.ContainerFromIndex(DistantOffset) is not null)
        {
            throw new InvalidOperationException("The starting viewport must realize only nearby containers.");
        }

        _viewer.ScrollToVerticalOffset(DistantOffset);
        LayoutList();
        if (Math.Abs(_viewer.VerticalOffset - DistantOffset) > OffsetTolerance || _list.ItemContainerGenerator.ContainerFromIndex(DistantOffset) is null)
        {
            throw new InvalidOperationException("The scroll must realize a distant viewport.");
        }

        _viewer.ScrollToVerticalOffset(0);
        LayoutList();
    }

    /// <summary>Alternates between two viewports and returns the new offset.</summary>
    /// <param name="distance">The scroll distance in logical rows.</param>
    /// <returns>The logical start of the viewport.</returns>
    [Benchmark]
    [Arguments(1)]
    [Arguments(DistantOffset)]
    public double RecycleListViewport(int distance)
    {
        _viewer!.ScrollToVerticalOffset(_scrollAway ? distance : 0);
        _scrollAway = !_scrollAway;
        LayoutList();
        return _viewer.VerticalOffset;
    }

    /// <summary>Measures and shapes a label displayed on successive frames.</summary>
    /// <returns>The text extent plus the number of logical clusters.</returns>
    [Benchmark]
    public double MeasureAndShapeLabel()
    {
        const string label = "Pump station online";
        var size = _measurer.Measure(label, LabelSize, LabelTypeface);
        return size.Width + _measurer.Shape(label, LabelSize, LabelTypeface).Count;
    }

    /// <summary>Creates the scroll content presenter with its normal template bindings.</summary>
    /// <param name="owner">The template's scroll viewer.</param>
    /// <returns>The configured presenter.</returns>
    private static ScrollContentPresenter CreatePresenter(Control owner)
    {
        var presenter = new ScrollContentPresenter();
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(ContentControl.ContentProperty) });
        _ = presenter.SetTemplateBinding(
            ScrollContentPresenter.CanContentScrollProperty,
            new Binding { Source = owner, Path = new(ScrollViewer.CanContentScrollProperty) });
        return presenter;
    }

    /// <summary>Measures and lays out the current list viewport.</summary>
    private void LayoutList()
    {
        _list!.Measure(Viewport);
        _list.Arrange(new(Viewport));
        _list.UpdateLayout();
    }
}
