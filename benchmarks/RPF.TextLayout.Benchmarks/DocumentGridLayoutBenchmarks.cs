// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Documents;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>
/// Measures the multi-page grid of a document viewer through its public entry points: a layout pass that finds nothing changed, scrolling by a row and by a
/// page, going to the middle and the last page and back, and zooming. The documents have 4, 24 and 200 pages, so work that grows with the number of pages
/// of the document, and not only with the pages in view, shows.
/// </summary>
[MemoryDiagnoser]
public class DocumentGridLayoutBenchmarks
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 816;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 1056;

    /// <summary>The width of the host of the viewer.</summary>
    private const double ViewerWidth = 1200;

    /// <summary>The height of the host of the viewer.</summary>
    private const double ViewerHeight = 1200;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 4;

    /// <summary>The number of layout passes that follow a change.</summary>
    private const int ChangePasses = 2;

    /// <summary>The divisor that gives the middle page.</summary>
    private const int MiddleDivisor = 2;

    /// <summary>The zoom that the zoom benchmark changes to, in percent.</summary>
    private const double ZoomedPercent = 60;

    /// <summary>The zoom of the viewer, in percent.</summary>
    private const double NormalPercent = 100;

    /// <summary>The distance that scrolls by a bit more than a row.</summary>
    private const double ScrollDistance = 300;

    /// <summary>The viewer of the document.</summary>
    private DocumentViewer? _viewer;

    /// <summary>The host of the viewer.</summary>
    private Grid? _host;

    /// <summary>Gets or sets the number of pages of the document.</summary>
    [Params(4, 24, 200)]
    public int Pages { get; set; }

    /// <summary>Creates the document, shows it in a viewer and lays it out.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var document = new FixedDocument();
        for (var page = 0; page < Pages; page++)
        {
            _ = document.Pages.Add(new PageContent { Child = new FixedPage { Width = PageWidth, Height = PageHeight } });
        }

        _viewer = new() { Document = document };
        _host = new() { Width = ViewerWidth, Height = ViewerHeight };
        _ = _host.Children.Add(new AdornerDecorator { Child = _viewer });
        Layout(LayoutPasses);
    }

    /// <summary>Lays the viewer out when nothing has changed.</summary>
    /// <returns>The number of page views in view.</returns>
    [Benchmark]
    public int LayoutUnchanged()
    {
        Layout(1);
        return _viewer!.PageViews.Count;
    }

    /// <summary>Scrolls down by a bit more than a row and back.</summary>
    /// <returns>The number of page views in view.</returns>
    [Benchmark]
    public int ScrollDownAndBack()
    {
        _viewer!.VerticalOffset = ScrollDistance;
        Layout(ChangePasses);
        var count = _viewer.PageViews.Count;
        _viewer.VerticalOffset = 0;
        Layout(ChangePasses);
        return count + _viewer.PageViews.Count;
    }

    /// <summary>Goes to the middle page and back to the first.</summary>
    /// <returns>The master page number after the moves.</returns>
    [Benchmark]
    public int GoToMiddlePageAndBack()
    {
        _viewer!.GoToPage((Pages / MiddleDivisor) + 1);
        Layout(ChangePasses);
        var middle = _viewer.MasterPageNumber;
        _viewer.GoToPage(1);
        Layout(ChangePasses);
        return middle + _viewer.MasterPageNumber;
    }

    /// <summary>Goes to the last page and back to the first.</summary>
    /// <returns>The master page number after the moves.</returns>
    [Benchmark]
    public int GoToLastPageAndBack()
    {
        _viewer!.GoToPage(Pages);
        Layout(ChangePasses);
        var last = _viewer.MasterPageNumber;
        _viewer.GoToPage(1);
        Layout(ChangePasses);
        return last + _viewer.MasterPageNumber;
    }

    /// <summary>Zooms out and back in.</summary>
    /// <returns>The number of page views in view.</returns>
    [Benchmark]
    public int ZoomOutAndBack()
    {
        _viewer!.Zoom = ZoomedPercent;
        Layout(ChangePasses);
        var count = _viewer.PageViews.Count;
        _viewer.Zoom = NormalPercent;
        Layout(ChangePasses);
        return count + _viewer.PageViews.Count;
    }

    /// <summary>Measures and arranges the host.</summary>
    /// <param name="passes">The number of passes.</param>
    private void Layout(int passes)
    {
        for (var pass = 0; pass < passes; pass++)
        {
            _host!.InvalidateMeasure();
            _host.Measure(new(ViewerWidth, ViewerHeight));
            _host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            _host.UpdateLayout();
        }
    }
}
