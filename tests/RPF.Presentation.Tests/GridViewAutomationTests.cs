// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using RPF.Presentation.Automation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the automation peers of the grid view, its header row and its column headers, including the order after columns move.</summary>
[NotInParallel]
public sealed class GridViewAutomationTests
{
    /// <summary>The width a client resizes a header to.</summary>
    private const double ResizeWidth = 120;

    /// <summary>The height a client resizes a header to.</summary>
    private const double ResizeHeight = 30;

    /// <summary>The number of columns of the probes.</summary>
    private const int ColumnCount = 2;

    /// <summary>The number of items of the probes.</summary>
    private const int ItemCount = 3;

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

    /// <summary>The header row presenter peer is a header whose children are the normal column headers in the order of the columns, also after a move.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HeaderRowPeerListsTheColumnHeadersInColumnOrder()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var peer = UIElementAutomationPeer.CreatePeerForElement(GridViewTestHost.Presenter(listView))!;
        var before = Owners(peer.GetChildren());
        view.Columns.Move(0, 1);
        GridViewTestHost.Layout(listView);
        peer.InvalidatePeer();
        var after = Owners(peer.GetChildren());

        await Assert.That(peer).IsTypeOf<GridViewHeaderRowPresenterAutomationPeer>();
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Header);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(GridViewHeaderRowPresenter));
        await Assert.That(before.Count).IsEqualTo(ColumnCount);
        await Assert.That(before[0]).IsSameReferenceAs(GridViewTestHost.HeaderOf(listView, view.Columns[1]));
        await Assert.That(after[0]).IsSameReferenceAs(GridViewTestHost.HeaderOf(listView, view.Columns[0]));
        await Assert.That(after[1]).IsSameReferenceAs(GridViewTestHost.HeaderOf(listView, view.Columns[1]));
    }

    /// <summary>The column header peer is a header item that can be invoked and resized but neither moved nor rotated.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColumnHeaderPeerInvokesAndResizes()
    {
        var listView = GridViewTestHost.Create();
        var header = GridViewTestHost.Headers(listView)[0];
        var peer = UIElementAutomationPeer.CreatePeerForElement(header)!;
        var clicks = 0;
        header.Click += (_, _) => clicks++;
        var invoke = (IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!;
        var transform = (ITransformProvider)peer.GetPattern(PatternInterface.Transform)!;

        invoke.Invoke();
        transform.Resize(ResizeWidth, ResizeHeight);
        GridViewTestHost.Layout(listView);

        await Assert.That(peer).IsTypeOf<GridViewColumnHeaderAutomationPeer>();
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.HeaderItem);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(GridViewColumnHeader));
        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(transform.CanMove).IsFalse();
        await Assert.That(transform.CanResize).IsTrue();
        await Assert.That(transform.CanRotate).IsFalse();
        await Assert.That(header.Column!.Width).IsEqualTo(ResizeWidth);
        await Assert.That(header.Height).IsEqualTo(ResizeHeight);
        await Assert.That(() => transform.Move(0, 0)).Throws<InvalidOperationException>();
        await Assert.That(() => transform.Resize(-1, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A disabled header cannot be invoked or resized.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledHeaderCannotBeInvokedOrResized()
    {
        var listView = GridViewTestHost.Create();
        var header = GridViewTestHost.Headers(listView)[0];
        header.IsEnabled = false;
        var peer = UIElementAutomationPeer.CreatePeerForElement(header)!;

        await Assert.That(() => ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke()).Throws<ElementNotEnabledException>();
        await Assert.That(() => ((ITransformProvider)peer.GetPattern(PatternInterface.Transform)!).Resize(1, 1)).Throws<ElementNotEnabledException>();
    }

    /// <summary>The list view peer exposes the grid and the table patterns with the column count, the row count and the column headers in the current order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ListViewPeerExposesGridAndTablePatterns()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var peer = UIElementAutomationPeer.CreatePeerForElement(listView)!;
        var grid = (IGridProvider)peer.GetPattern(PatternInterface.Grid)!;
        var table = (ITableProvider)peer.GetPattern(PatternInterface.Table)!;

        view.Columns.Move(0, 1);
        GridViewTestHost.Layout(listView);

        await Assert.That(grid.ColumnCount).IsEqualTo(ColumnCount);
        await Assert.That(grid.RowCount).IsEqualTo(ItemCount);
        await Assert.That(table.RowOrColumnMajor).IsEqualTo(RowOrColumnMajor.RowMajor);
        await Assert.That(table.GetColumnHeaders().Length).IsEqualTo(ColumnCount);
        await Assert.That(table.GetRowHeaders().Length).IsEqualTo(0);
        await Assert.That(grid.GetItem(0, 0)).IsNotNull();
    }

    /// <summary>The cells of a row appear to automation in the order of the columns after a move.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RowCellsFollowTheColumnOrder()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        var peer = UIElementAutomationPeer.CreatePeerForElement(listView)!;
        _ = peer.GetChildren();
        view.Columns.Move(0, 1);
        GridViewTestHost.Layout(listView);
        peer.InvalidatePeer();

        var row = peer.GetChildren()[1];
        var cells = row.GetChildren();

        await Assert.That(cells.Count).IsEqualTo(ColumnCount);
        await Assert.That(((TextBlock)((UIElementAutomationPeer)cells[0]).Owner).Text).IsEqualTo("item0");
        await Assert.That(((TextBlock)((UIElementAutomationPeer)cells[1]).Owner).Text).IsEqualTo("5");
    }

    /// <summary>A change of the number of columns or of items is reported to automation clients as a change of the column count or of the row count.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ColumnCountAndRowCountChangesAreReported()
    {
        var listView = GridViewTestHost.Create();
        var view = (GridView)listView.View!;
        _ = UIElementAutomationPeer.CreatePeerForElement(listView)!;
        var recorder = new Recorder();
        using var registration = AutomationPeerObservers.Register(recorder);

        view.Columns.Add(new GridViewColumn { Header = "C" });
        _ = listView.Items.Add("more");

        await Assert.That(recorder.Changes).Contains((GridPatternIdentifiers.ColumnCountProperty, ColumnCount, ColumnCount + 1));
        await Assert.That(recorder.Changes).Contains((GridPatternIdentifiers.RowCountProperty, ItemCount, ItemCount + 1));
    }

    /// <summary>Gets the owners of automation peers.</summary>
    /// <param name="peers">The peers.</param>
    /// <returns>The elements that the peers describe.</returns>
    private static List<UIElement> Owners(List<AutomationPeer> peers)
    {
        var owners = new List<UIElement>();
        foreach (var peer in peers)
        {
            owners.Add(((UIElementAutomationPeer)peer).Owner);
        }

        return owners;
    }

    /// <summary>Records the property changes that automation peers report.</summary>
    private sealed class Recorder : IAutomationPeerObserver
    {
        /// <summary>Gets the property, the old value and the new value of every change.</summary>
        internal List<(AutomationProperty Property, object? OldValue, object? NewValue)> Changes { get; } = [];

        /// <inheritdoc/>
        public void PeerInvalidated(AutomationPeer peer, AutomationPeerInvalidation invalidation)
        {
        }

        /// <inheritdoc/>
        public void RootsChanged()
        {
        }

        /// <inheritdoc/>
        public void PropertyChanged(AutomationPeer peer, AutomationProperty automationProperty, object? oldValue, object? newValue) => Changes.Add((automationProperty, oldValue, newValue));

        /// <inheritdoc/>
        public void EventRaised(AutomationPeer peer, AutomationEvents eventId)
        {
        }

        /// <inheritdoc/>
        public void NotificationRaised(AutomationPeer peer, AutomationNotificationKind kind, AutomationNotificationProcessing processing, string displayString, string activityId)
        {
        }
    }
}
