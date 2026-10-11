// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks that the patterns of a native provider reach managed code: a native provider is the bridge object of a fake element, so every call crosses a real function table.</summary>
public sealed class UiaNativePatternTests
{
    /// <summary>The value that the range value pattern is set to.</summary>
    private const double NewRangeValue = 7.25;

    /// <summary>The row of the grid item that is asked for.</summary>
    private const int ItemRow = 1;

    /// <summary>The column of the grid item that is asked for.</summary>
    private const int ItemColumn = 2;

    /// <summary>The number of row headers that the fake table returns.</summary>
    private const int RowHeaderCount = 2;

    /// <summary>The horizontal position that the transform pattern moves to.</summary>
    private const double MoveX = 1.5;

    /// <summary>The vertical position that the transform pattern moves to.</summary>
    private const double MoveY = 2.5;

    /// <summary>The time that the window pattern is asked to wait.</summary>
    private const int IdleMilliseconds = 250;

    /// <summary>The width that the transform pattern resizes to.</summary>
    private const double ResizeWidth = 30.5;

    /// <summary>The height that the transform pattern resizes to.</summary>
    private const double ResizeHeight = 40.5;

    /// <summary>Verifies the invoke, toggle, value and expand collapse patterns of a native provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SimplePatternsReachTheNativeProvider()
    {
        var (services, native, patterns) = Create();
        var invoke = (IInvokeProvider)native.GetPatternProvider(InvokePatternIdentifiers.Pattern.Id);
        var toggle = (IToggleProvider)native.GetPatternProvider(TogglePatternIdentifiers.Pattern.Id);
        var value = (IValueProvider)native.GetPatternProvider(ValuePatternIdentifiers.Pattern.Id);
        var expand = (IExpandCollapseProvider)native.GetPatternProvider(ExpandCollapsePatternIdentifiers.Pattern.Id);
        invoke.Invoke();
        toggle.Toggle();
        value.SetValue("typed");
        expand.Expand();
        expand.Collapse();
        await Assert.That(toggle.ToggleState).IsEqualTo(ToggleState.Indeterminate);
        await Assert.That(value.Value).IsEqualTo("text");
        await Assert.That(value.IsReadOnly).IsTrue();
        await Assert.That(expand.ExpandCollapseState).IsEqualTo(ExpandCollapseState.PartiallyExpanded);
        await Assert.That(patterns.Log).IsEquivalentTo(["invoke", "toggle", "value typed", "expand", "collapse"]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies the range value and selection item patterns of a native provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeAndSelectionItemPatternsReachTheNativeProvider()
    {
        var (_, native, patterns) = Create();
        var range = (IRangeValueProvider)native.GetPatternProvider(RangeValuePatternIdentifiers.Pattern.Id);
        var item = (ISelectionItemProvider)native.GetPatternProvider(SelectionItemPatternIdentifiers.Pattern.Id);
        range.SetValue(NewRangeValue);
        item.Select();
        item.AddToSelection();
        item.RemoveFromSelection();
        await Assert.That(range.Value).IsEqualTo(FakeUiaPatterns.RangeCurrent);
        await Assert.That(range.Maximum).IsEqualTo(FakeUiaPatterns.RangeMaximum);
        await Assert.That(range.Minimum).IsEqualTo(FakeUiaPatterns.RangeMinimum);
        await Assert.That(range.LargeChange).IsEqualTo(FakeUiaPatterns.LargeStep);
        await Assert.That(range.SmallChange).IsEqualTo(FakeUiaPatterns.SmallStep);
        await Assert.That(range.IsReadOnly).IsTrue();
        await Assert.That(item.IsSelected).IsTrue();
        await Assert.That(item.SelectionContainer).IsNotNull();
        await Assert.That(patterns.Log).IsEquivalentTo([$"range {NewRangeValue}", "select", "add", "remove"]);
    }

    /// <summary>Verifies the selection, scroll, scroll item and virtualized item patterns of a native provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectionAndScrollPatternsReachTheNativeProvider()
    {
        var (services, native, patterns) = Create();
        var selection = (ISelectionProvider)native.GetPatternProvider(SelectionPatternIdentifiers.Pattern.Id);
        var scroll = (IScrollProvider)native.GetPatternProvider(ScrollPatternIdentifiers.Pattern.Id);
        var scrollItem = (IScrollItemProvider)native.GetPatternProvider(ScrollItemPatternIdentifiers.Pattern.Id);
        var virtualized = (IVirtualizedItemProvider)native.GetPatternProvider(VirtualizedItemPatternIdentifiers.Pattern.Id);
        scroll.Scroll(ScrollAmount.LargeIncrement, ScrollAmount.SmallDecrement);
        scroll.SetScrollPercent(FakeUiaPatterns.HorizontalPercent, FakeUiaPatterns.VerticalPercent);
        scrollItem.ScrollIntoView();
        virtualized.Realize();
        await Assert.That(selection.CanSelectMultiple).IsTrue();
        await Assert.That(selection.IsSelectionRequired).IsFalse();
        await Assert.That(selection.GetSelection().Length).IsEqualTo(1);
        await Assert.That(scroll.HorizontalScrollPercent).IsEqualTo(FakeUiaPatterns.HorizontalPercent);
        await Assert.That(scroll.VerticalScrollPercent).IsEqualTo(FakeUiaPatterns.VerticalPercent);
        await Assert.That(scroll.HorizontalViewSize).IsEqualTo(FakeUiaPatterns.HorizontalView);
        await Assert.That(scroll.VerticalViewSize).IsEqualTo(FakeUiaPatterns.VerticalView);
        await Assert.That(scroll.HorizontallyScrollable).IsFalse();
        await Assert.That(scroll.VerticallyScrollable).IsTrue();
        await Assert.That(patterns.Log).IsEquivalentTo(
        [
            "scroll LargeIncrement SmallDecrement",
            $"percent {FakeUiaPatterns.HorizontalPercent} {FakeUiaPatterns.VerticalPercent}",
            "into view",
            "realize",
        ]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies the grid, grid item, table and table item patterns of a native provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GridAndTablePatternsReachTheNativeProvider()
    {
        var (_, native, patterns) = Create();
        var grid = (IGridProvider)native.GetPatternProvider(GridPatternIdentifiers.Pattern.Id);
        var gridItem = (IGridItemProvider)native.GetPatternProvider(GridItemPatternIdentifiers.Pattern.Id);
        var table = (ITableProvider)native.GetPatternProvider(TablePatternIdentifiers.Pattern.Id);
        var tableItem = (ITableItemProvider)native.GetPatternProvider(TableItemPatternIdentifiers.Pattern.Id);
        await Assert.That(grid.RowCount).IsEqualTo(FakeUiaPatterns.Rows);
        await Assert.That(grid.ColumnCount).IsEqualTo(FakeUiaPatterns.Columns);
        await Assert.That(grid.GetItem(ItemRow, ItemColumn)).IsNotNull();
        await Assert.That(gridItem.Row).IsEqualTo(FakeUiaPatterns.RowIndex);
        await Assert.That(gridItem.Column).IsEqualTo(FakeUiaPatterns.ColumnIndex);
        await Assert.That(gridItem.RowSpan).IsEqualTo(FakeUiaPatterns.RowsSpanned);
        await Assert.That(gridItem.ColumnSpan).IsEqualTo(FakeUiaPatterns.ColumnsSpanned);
        await Assert.That(gridItem.ContainingGrid).IsNotNull();
        await Assert.That(table.RowOrColumnMajor).IsEqualTo(RowOrColumnMajor.ColumnMajor);
        await Assert.That(table.GetRowHeaders().Length).IsEqualTo(RowHeaderCount);
        await Assert.That(table.GetColumnHeaders().Length).IsEqualTo(0);
        await Assert.That(tableItem.GetRowHeaderItems().Length).IsEqualTo(1);
        await Assert.That(tableItem.GetColumnHeaderItems()).IsNull();
        await Assert.That(patterns.Log).IsEquivalentTo([$"item {ItemRow} {ItemColumn}"]);
    }

    /// <summary>Verifies the window, transform, dock, multiple view and synchronized input patterns of a native provider.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WindowAndLayoutPatternsReachTheNativeProvider()
    {
        var (services, native, patterns) = Create();
        var window = (IWindowProvider)native.GetPatternProvider(WindowPatternIdentifiers.Pattern.Id);
        var transform = (ITransformProvider)native.GetPatternProvider(TransformPatternIdentifiers.Pattern.Id);
        var dock = (IDockProvider)native.GetPatternProvider(DockPatternIdentifiers.Pattern.Id);
        var views = (IMultipleViewProvider)native.GetPatternProvider(MultipleViewPatternIdentifiers.Pattern.Id);
        var input = (ISynchronizedInputProvider)native.GetPatternProvider(SynchronizedInputPatternIdentifiers.Pattern.Id);
        window.SetVisualState(WindowVisualState.Minimized);
        window.Close();
        var idle = window.WaitForInputIdle(IdleMilliseconds);
        transform.Move(MoveX, MoveY);
        transform.Resize(ResizeWidth, ResizeHeight);
        transform.Rotate(NewRangeValue);
        dock.SetDockPosition(DockPosition.Top);
        views.SetCurrentView(FakeUiaPatterns.OtherViewId);
        input.StartListening(SynchronizedInputType.KeyUp);
        input.Cancel();
        await Assert.That(idle).IsTrue();
        await Assert.That(window.Maximizable).IsTrue();
        await Assert.That(window.Minimizable).IsFalse();
        await Assert.That(window.IsModal).IsTrue();
        await Assert.That(window.IsTopmost).IsTrue();
        await Assert.That(window.VisualState).IsEqualTo(WindowVisualState.Maximized);
        await Assert.That(window.InteractionState).IsEqualTo(WindowInteractionState.BlockedByModalWindow);
        await Assert.That(transform.CanMove).IsTrue();
        await Assert.That(transform.CanResize).IsFalse();
        await Assert.That(transform.CanRotate).IsTrue();
        await Assert.That(dock.DockPosition).IsEqualTo(DockPosition.Right);
        await Assert.That(views.CurrentView).IsEqualTo(FakeUiaPatterns.CurrentViewId);
        await Assert.That(views.GetViewName(FakeUiaPatterns.CurrentViewId)).IsEqualTo("current");
        await Assert.That(views.GetSupportedViews()).IsEquivalentTo([FakeUiaPatterns.CurrentViewId, FakeUiaPatterns.OtherViewId]);
        await Assert.That(patterns.Log).IsEquivalentTo(
        [
            "state Minimized",
            "close",
            $"idle {IdleMilliseconds}",
            $"move {MoveX} {MoveY}",
            $"resize {ResizeWidth} {ResizeHeight}",
            $"rotate {NewRangeValue}",
            "dock Top",
            $"view {FakeUiaPatterns.OtherViewId}",
            "listen KeyUp",
            "cancel",
        ]);
        await Assert.That(services.LiveStrings).IsEqualTo(0);
    }

    /// <summary>Verifies that a pattern that the native provider lacks gives null, and that the item container pattern is wrapped.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MissingPatternsGiveNullAndTheItemContainerIsWrapped()
    {
        var (_, native, _) = Create();
        await Assert.That(native.GetPatternProvider(TextPatternIdentifiers.Pattern.Id)).IsNull();
        await Assert.That(native.GetPatternProvider(ItemContainerPatternIdentifiers.Pattern.Id) is IItemContainerProvider).IsTrue();
        await Assert.That(native.GetPatternProvider(0)).IsNull();
    }

    /// <summary>Verifies that a failure of the native pattern becomes the exception of the managed interface.</summary>
    /// <param name="hresult">The failure code.</param>
    /// <param name="expected">The expected exception type.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(UiaConstants.ElementNotEnabled, typeof(ElementNotEnabledException))]
    [Arguments(UiaConstants.ElementNotAvailable, typeof(ElementNotAvailableException))]
    [Arguments(UiaConstants.NotSupported, typeof(NotSupportedException))]
    [Arguments(UiaConstants.InvalidOperation, typeof(InvalidOperationException))]
    [Arguments(OleConstants.InvalidArgument, typeof(ArgumentException))]
    [Arguments(OleConstants.Unexpected, typeof(InvalidOperationException))]
    public async Task FailuresBecomeExceptions(int hresult, Type expected)
    {
        var error = Capture(() => UiaNativePattern.Check(hresult));
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.GetType()).IsEqualTo(expected);
        await Assert.That(Capture(static () => UiaNativePattern.Check(OleConstants.Ok))).IsNull();
        await Assert.That(Capture(static () => UiaNativePattern.Check(OleConstants.Unexpected))!.HResult).IsEqualTo(OleConstants.Unexpected);
    }

    /// <summary>Creates a bridge, a native provider that views an element with every pattern, and the pattern provider.</summary>
    /// <returns>The services, the native provider and the patterns.</returns>
    private static (FakeUiaServices Services, UiaNativeProvider Native, FakeUiaPatterns Patterns) Create()
    {
        FakeUiaServices services = new();
        UiaBridge bridge = new(services, new InlineUiaThread());
        FakeUiaElement element = new();
        FakeUiaPatterns patterns = new() { Element = element };
        AutomationPattern[] supported =
        [
            InvokePatternIdentifiers.Pattern,
            TogglePatternIdentifiers.Pattern,
            ValuePatternIdentifiers.Pattern,
            RangeValuePatternIdentifiers.Pattern,
            SelectionItemPatternIdentifiers.Pattern,
            ExpandCollapsePatternIdentifiers.Pattern,
            SelectionPatternIdentifiers.Pattern,
            ScrollPatternIdentifiers.Pattern,
            ScrollItemPatternIdentifiers.Pattern,
            VirtualizedItemPatternIdentifiers.Pattern,
            GridPatternIdentifiers.Pattern,
            GridItemPatternIdentifiers.Pattern,
            TablePatternIdentifiers.Pattern,
            TableItemPatternIdentifiers.Pattern,
            WindowPatternIdentifiers.Pattern,
            TransformPatternIdentifiers.Pattern,
            DockPatternIdentifiers.Pattern,
            MultipleViewPatternIdentifiers.Pattern,
            SynchronizedInputPatternIdentifiers.Pattern,
            ItemContainerPatternIdentifiers.Pattern,
        ];
        for (var index = 0; index < supported.Length; index++)
        {
            element.Patterns[supported[index].Id] = patterns;
        }

        var native = UiaNativeProvider.Wrap(services, bridge.Wrap(element).Acquire(UiaElementVtables.SimpleIid));
        return (services, native, patterns);
    }

    /// <summary>Runs an action and returns what it throws.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }
}
