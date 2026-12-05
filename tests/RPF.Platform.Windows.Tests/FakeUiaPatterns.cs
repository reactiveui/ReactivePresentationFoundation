// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows.Tests;

/// <summary>A pattern provider that implements every pattern interface that the bridge wraps, and records the calls.</summary>
internal sealed class FakeUiaPatterns : IInvokeProvider, IToggleProvider, IValueProvider, IRangeValueProvider, ISelectionProvider, ISelectionItemProvider,
    IExpandCollapseProvider, IScrollProvider, IScrollItemProvider, ITableProvider, ITableItemProvider, IWindowProvider, ITransformProvider, IDockProvider,
    IMultipleViewProvider, IVirtualizedItemProvider, IItemContainerProvider, ISynchronizedInputProvider
{
    /// <summary>The current value of the range.</summary>
    public const double RangeCurrent = 2.5;

    /// <summary>The maximum of the range.</summary>
    public const double RangeMaximum = 10;

    /// <summary>The minimum of the range.</summary>
    public const double RangeMinimum = -10;

    /// <summary>The large change of the range.</summary>
    public const double LargeStep = 3;

    /// <summary>The small change of the range.</summary>
    public const double SmallStep = 0.5;

    /// <summary>The horizontal scroll percentage.</summary>
    public const double HorizontalPercent = 12.5;

    /// <summary>The vertical scroll percentage.</summary>
    public const double VerticalPercent = 50;

    /// <summary>The horizontal view size.</summary>
    public const double HorizontalView = 75;

    /// <summary>The vertical view size.</summary>
    public const double VerticalView = 25;

    /// <summary>The number of rows.</summary>
    public const int Rows = 4;

    /// <summary>The number of columns.</summary>
    public const int Columns = 5;

    /// <summary>The row of the item.</summary>
    public const int RowIndex = 2;

    /// <summary>The column of the item.</summary>
    public const int ColumnIndex = 3;

    /// <summary>The row span of the item.</summary>
    public const int RowsSpanned = 6;

    /// <summary>The column span of the item.</summary>
    public const int ColumnsSpanned = 7;

    /// <summary>The identifier of the current view.</summary>
    public const int CurrentViewId = 3;

    /// <summary>The identifier of the other view.</summary>
    public const int OtherViewId = 8;

    /// <inheritdoc/>
    public ToggleState ToggleState { get; set; } = ToggleState.Indeterminate;

    /// <inheritdoc/>
    public string Value { get; set; } = "text";

    /// <inheritdoc/>
    public bool IsReadOnly { get; set; } = true;

    /// <inheritdoc/>
    double IRangeValueProvider.Value => RangeCurrent;

    /// <inheritdoc/>
    public double Maximum => RangeMaximum;

    /// <inheritdoc/>
    public double Minimum => RangeMinimum;

    /// <inheritdoc/>
    public double LargeChange => LargeStep;

    /// <inheritdoc/>
    public double SmallChange => SmallStep;

    /// <inheritdoc/>
    public bool CanSelectMultiple => true;

    /// <inheritdoc/>
    public bool IsSelectionRequired => false;

    /// <inheritdoc/>
    public bool IsSelected => true;

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer => Element!;

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => ExpandCollapseState.PartiallyExpanded;

    /// <inheritdoc/>
    public double HorizontalScrollPercent => HorizontalPercent;

    /// <inheritdoc/>
    public double VerticalScrollPercent => VerticalPercent;

    /// <inheritdoc/>
    public double HorizontalViewSize => HorizontalView;

    /// <inheritdoc/>
    public double VerticalViewSize => VerticalView;

    /// <inheritdoc/>
    public bool HorizontallyScrollable => false;

    /// <inheritdoc/>
    public bool VerticallyScrollable => true;

    /// <inheritdoc/>
    public int RowCount => Rows;

    /// <inheritdoc/>
    public int ColumnCount => Columns;

    /// <inheritdoc/>
    public int Row => RowIndex;

    /// <inheritdoc/>
    public int Column => ColumnIndex;

    /// <inheritdoc/>
    public int RowSpan => RowsSpanned;

    /// <inheritdoc/>
    public int ColumnSpan => ColumnsSpanned;

    /// <inheritdoc/>
    public IRawElementProviderSimple ContainingGrid => Element!;

    /// <inheritdoc/>
    public RowOrColumnMajor RowOrColumnMajor => RowOrColumnMajor.ColumnMajor;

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

    /// <inheritdoc/>
    public bool CanMove => true;

    /// <inheritdoc/>
    public bool CanResize => false;

    /// <inheritdoc/>
    public bool CanRotate => true;

    /// <inheritdoc/>
    public DockPosition DockPosition => DockPosition.Right;

    /// <inheritdoc/>
    public int CurrentView => CurrentViewId;

        /// <summary>Gets the log of the calls.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Gets or sets the element that the element-valued members return.</summary>
    internal IRawElementProviderSimple? Element { get; set; }

    /// <inheritdoc/>
    public void Invoke() => Log.Add("invoke");

    /// <inheritdoc/>
    public void Toggle() => Log.Add("toggle");

    /// <inheritdoc/>
    public void SetValue(string value) => Log.Add($"value {value}");

    /// <inheritdoc/>
    public void SetValue(double value) => Log.Add($"range {value}");

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection() => [Element!];

    /// <inheritdoc/>
    public void Select() => Log.Add("select");

    /// <inheritdoc/>
    public void AddToSelection() => Log.Add("add");

    /// <inheritdoc/>
    public void RemoveFromSelection() => Log.Add("remove");

    /// <inheritdoc/>
    public void Expand() => Log.Add("expand");

    /// <inheritdoc/>
    public void Collapse() => Log.Add("collapse");

    /// <inheritdoc/>
    public void Scroll(ScrollAmount horizontalAmount, ScrollAmount verticalAmount) => Log.Add($"scroll {horizontalAmount} {verticalAmount}");

    /// <inheritdoc/>
    public void SetScrollPercent(double horizontalPercent, double verticalPercent) => Log.Add($"percent {horizontalPercent} {verticalPercent}");

    /// <inheritdoc/>
    public void ScrollIntoView() => Log.Add("into view");

    /// <inheritdoc/>
    public IRawElementProviderSimple GetItem(int row, int column)
    {
        Log.Add($"item {row} {column}");
        return Element!;
    }

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetRowHeaders() => [Element!, Element!];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetColumnHeaders() => [];

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetRowHeaderItems() => GetSelection();

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetColumnHeaderItems() => null!;

    /// <inheritdoc/>
    public void SetVisualState(WindowVisualState state) => Log.Add($"state {state}");

    /// <inheritdoc/>
    public void Close() => Log.Add("close");

    /// <inheritdoc/>
    public bool WaitForInputIdle(int milliseconds)
    {
        Log.Add($"idle {milliseconds}");
        return true;
    }

    /// <inheritdoc/>
    public void Move(double x, double y) => Log.Add($"move {x} {y}");

    /// <inheritdoc/>
    public void Resize(double width, double height) => Log.Add($"resize {width} {height}");

    /// <inheritdoc/>
    public void Rotate(double degrees) => Log.Add($"rotate {degrees}");

    /// <inheritdoc/>
    public void SetDockPosition(DockPosition dockPosition) => Log.Add($"dock {dockPosition}");

    /// <inheritdoc/>
    public string GetViewName(int viewId) => viewId == CurrentViewId ? "current" : null!;

    /// <inheritdoc/>
    public void SetCurrentView(int viewId) => Log.Add($"view {viewId}");

    /// <inheritdoc/>
    public int[] GetSupportedViews() => [CurrentViewId, OtherViewId];

    /// <inheritdoc/>
    public void Realize() => Log.Add("realize");

    /// <inheritdoc/>
    public IRawElementProviderSimple FindItemByProperty(IRawElementProviderSimple startAfter, int propertyId, object value)
    {
        Log.Add($"find {startAfter is not null} {propertyId} {value}");
        return Element!;
    }

    /// <inheritdoc/>
    public void StartListening(SynchronizedInputType inputType) => Log.Add($"listen {inputType}");

    /// <inheritdoc/>
    public void Cancel() => Log.Add("cancel");
}
