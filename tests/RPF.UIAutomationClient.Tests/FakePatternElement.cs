// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.UIAutomationClient.Tests;

/// <summary>An element that supports sixteen patterns through one provider and records the calls it gets.</summary>
internal sealed class FakePatternElement : IRawElementProviderSimple,
    IDockProvider,
    IExpandCollapseProvider,
    IMultipleViewProvider,
    IScrollProvider,
    IScrollItemProvider,
    ISelectionItemProvider,
    ISynchronizedInputProvider,
    ITableProvider,
    ITableItemProvider,
    ITransformProvider,
    IVirtualizedItemProvider,
    IItemContainerProvider,
    IWindowProvider
{
    /// <summary>The number of rows of the grid.</summary>
    internal const int GridRows = 3;

    /// <summary>The number of columns of the grid.</summary>
    internal const int GridColumns = 4;

    /// <summary>The row of the grid item.</summary>
    internal const int ItemRow = 1;

    /// <summary>The column of the grid item.</summary>
    internal const int ItemColumn = 2;

    /// <summary>The number of rows the grid item spans.</summary>
    internal const int ItemRowSpan = 2;

    /// <summary>The number of columns the grid item spans.</summary>
    internal const int ItemColumnSpan = 3;

    /// <summary>The current view.</summary>
    internal const int ViewCurrent = 7;

    /// <summary>The other view.</summary>
    internal const int ViewOther = 9;

    /// <summary>The horizontal scroll position.</summary>
    internal const double ScrollHorizontal = 25;

    /// <summary>The vertical scroll position.</summary>
    internal const double ScrollVertical = 50;

    /// <summary>The horizontal size of the view.</summary>
    internal const double ViewHorizontal = 40;

    /// <summary>The vertical size of the view.</summary>
    internal const double ViewVertical = 60;

    /// <summary>The calls the provider got, in order.</summary>
    private readonly List<string> _calls = [];

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider => null!;

    /// <inheritdoc/>
    public DockPosition DockPosition => DockPosition.Left;

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public int RowCount => GridRows;

    /// <inheritdoc/>
    public int ColumnCount => GridColumns;

    /// <inheritdoc/>
    public int Row => ItemRow;

    /// <inheritdoc/>
    public int Column => ItemColumn;

    /// <inheritdoc/>
    public int RowSpan => ItemRowSpan;

    /// <inheritdoc/>
    public int ColumnSpan => ItemColumnSpan;

    /// <inheritdoc/>
    public IRawElementProviderSimple ContainingGrid => this;

    /// <inheritdoc/>
    public int CurrentView => ViewCurrent;

    /// <inheritdoc/>
    public double HorizontalScrollPercent => ScrollHorizontal;

    /// <inheritdoc/>
    public double VerticalScrollPercent => ScrollVertical;

    /// <inheritdoc/>
    public double HorizontalViewSize => ViewHorizontal;

    /// <inheritdoc/>
    public double VerticalViewSize => ViewVertical;

    /// <inheritdoc/>
    public bool HorizontallyScrollable => true;

    /// <inheritdoc/>
    public bool VerticallyScrollable => false;

    /// <inheritdoc/>
    public bool IsSelected => true;

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer => this;

    /// <inheritdoc/>
    public RowOrColumnMajor RowOrColumnMajor => RowOrColumnMajor.ColumnMajor;

    /// <inheritdoc/>
    public bool CanMove => true;

    /// <inheritdoc/>
    public bool CanResize => false;

    /// <inheritdoc/>
    public bool CanRotate => true;

    /// <inheritdoc/>
    public bool Maximizable => true;

    /// <inheritdoc/>
    public bool Minimizable => false;

    /// <inheritdoc/>
    public bool IsModal => true;

    /// <inheritdoc/>
    public WindowVisualState VisualState => WindowVisualState.Maximized;

    /// <inheritdoc/>
    public WindowInteractionState InteractionState => WindowInteractionState.BlockedByModalWindow;

    /// <inheritdoc/>
    public bool IsTopmost => true;

    /// <summary>Gets the calls the provider got, as text separated by commas.</summary>
    internal string Calls => string.Join(',', _calls);

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId) => patternId == TextPatternIdentifiers.Pattern.Id ? null! : this;

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId) => propertyId == AutomationElementIdentifiers.NameProperty.Id ? "Fake" : null!;

    /// <inheritdoc/>
    public void SetDockPosition(DockPosition dockPosition) => _calls.Add($"dock:{dockPosition}");

    /// <inheritdoc/>
    public void Expand() => _calls.Add("expand");

    /// <inheritdoc/>
    public void Collapse() => _calls.Add("collapse");

    /// <inheritdoc/>
    public IRawElementProviderSimple GetItem(int row, int column)
    {
        _calls.Add($"item:{row},{column}");
        return this;
    }

    /// <inheritdoc/>
    public string GetViewName(int viewId) => $"view{viewId}";

    /// <inheritdoc/>
    public void SetCurrentView(int viewId) => _calls.Add($"view:{viewId}");

    /// <inheritdoc/>
    public int[] GetSupportedViews() => [ViewCurrent, ViewOther];

    /// <inheritdoc/>
    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) => _calls.Add($"scroll:{horizontalAmount},{verticalAmount}");

    /// <inheritdoc/>
    public void SetScrollPercent(double horizontalPercent, double verticalPercent) => _calls.Add($"percent:{horizontalPercent},{verticalPercent}");

    /// <inheritdoc/>
    public void ScrollIntoView() => _calls.Add("into-view");

    /// <inheritdoc/>
    public void Select() => _calls.Add("select");

    /// <inheritdoc/>
    public void AddToSelection() => _calls.Add("add");

    /// <inheritdoc/>
    public void RemoveFromSelection() => _calls.Add("remove");

    /// <inheritdoc/>
    public void StartListening(SynchronizedInputType inputType) => _calls.Add($"listen:{inputType}");

    /// <inheritdoc/>
    public void Cancel() => _calls.Add("cancel");

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetRowHeaders() => [this, this, this];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetColumnHeaders() => [this, this];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetRowHeaderItems() => [this];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetColumnHeaderItems() => [];

    /// <inheritdoc/>
    public void Move(double x, double y) => _calls.Add($"move:{x},{y}");

    /// <inheritdoc/>
    public void Resize(double width, double height) => _calls.Add($"resize:{width},{height}");

    /// <inheritdoc/>
    public void Rotate(double degrees) => _calls.Add($"rotate:{degrees}");

    /// <inheritdoc/>
    public void Realize() => _calls.Add("realize");

    /// <inheritdoc/>
    public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter, int propertyId, object value)
    {
        _calls.Add($"find:{startAfter is null},{propertyId},{value}");
        return this;
    }

    /// <inheritdoc/>
    public void SetVisualState(WindowVisualState state) => _calls.Add($"state:{state}");

    /// <inheritdoc/>
    public void Close() => _calls.Add("close");

    /// <inheritdoc/>
    public bool WaitForInputIdle(int milliseconds)
    {
        _calls.Add($"idle:{milliseconds}");
        return true;
    }
}
