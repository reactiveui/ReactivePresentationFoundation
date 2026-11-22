// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the grid view, its columns and its automation peers.</summary>
[NotInParallel]
public sealed class GridViewTests
{
    /// <summary>A fixed column width.</summary>
    private const double FixedWidth = 80;

    /// <summary>The layout extent.</summary>
    private const double Extent = 400;

    /// <summary>The bound member.</summary>
    private const string Member = "Length";

    /// <summary>The text measurer restored after each test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a deterministic text measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Restores the preceding text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A column cannot belong to two collections.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ColumnCannotBeShared()
    {
        var column = new GridViewColumn();
        var first = new GridViewColumnCollection { column };
        var second = new GridViewColumnCollection();

        await Assert.That(() => second.Add(column)).ThrowsExactly<InvalidOperationException>();
        first.Clear();
        second.Add(column);
        await Assert.That(second.Count).IsEqualTo(1);
    }

    /// <summary>A fixed width becomes the actual width.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedWidthIsActualWidth()
    {
        var column = new GridViewColumn { Width = FixedWidth };

        await Assert.That(column.ActualWidth).IsEqualTo(FixedWidth);
    }

    /// <summary>The grid view starts empty and allows reorder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewDefaults()
    {
        var view = new GridView();

        await Assert.That(view.Columns.Count).IsEqualTo(0);
        await Assert.That(view.AllowsColumnReorder).IsTrue();
        await Assert.That(view.ToString()).Contains("Columns.Count:0");
    }

    /// <summary>The view prepares containers with the column collection and clears it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewSetsColumnCollectionOnItems()
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "Name", DisplayMemberBinding = new Binding("Name") });
        var listView = new ListView { View = view };
        _ = listView.Items.Add("one");
        ItemsLayout.Run(listView);

        var container = (ListViewItem)listView.ItemContainerGenerator.ContainerFromIndex(0)!;

        await Assert.That(GridView.GetColumnCollection(container)).IsSameReferenceAs(view.Columns);
        listView.View = null;
        await Assert.That(GridView.GetColumnCollection(container)).IsNull();
    }

    /// <summary>A list view with a grid view measures a header row above its rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListViewHostsHeaderAboveRows()
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "Name", Width = FixedWidth, DisplayMemberBinding = new Binding(Member) });
        var listView = new ListView { View = view };
        _ = listView.Items.Add("one");
        _ = listView.Items.Add("three");

        Layout(listView);

        await Assert.That(listView.DesiredSize.Height).IsGreaterThan(0);
        await Assert.That(view.Columns[0].ActualWidth).IsEqualTo(FixedWidth);
    }

    /// <summary>An auto-sized column grows to fit its content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AutoColumnFitsContent()
    {
        var width = await PopupTests.OnUiThread(static factory =>
        {
            GC.KeepAlive(factory);
            var view = new GridView();
            view.Columns.Add(new GridViewColumn { Header = "Header", DisplayMemberBinding = new Binding(Member) });
            var listView = new ListView { View = view };
            _ = listView.Items.Add("one");
            var window = new Window { Content = listView };
            window.Show();
            listView.UpdateLayout();
            var actual = view.Columns[0].ActualWidth;
            window.Close();
            return actual;
        });

        await Assert.That(width).IsGreaterThan(0);
    }

    /// <summary>The peers report their automation identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListViewPeerWithGridViewReportsPeers()
    {
        var view = new GridView();
        view.Columns.Add(new GridViewColumn { Header = "Name", DisplayMemberBinding = new Binding(Member) });
        var listView = new ListView { View = view };
        _ = listView.Items.Add("one");

        var peer = UIElementAutomationPeer.CreatePeerForElement(listView);

        await Assert.That(peer).IsTypeOf<ListViewAutomationPeer>();
        await Assert.That(peer!.GetChildren()).IsNotNull();
    }

    /// <summary>Lays out a list view.</summary>
    /// <param name="listView">The list view.</param>
    private static void Layout(ListView listView)
    {
        listView.Measure(new(Extent, Extent));
        listView.Arrange(new(0, 0, Extent, Extent));
    }
}
