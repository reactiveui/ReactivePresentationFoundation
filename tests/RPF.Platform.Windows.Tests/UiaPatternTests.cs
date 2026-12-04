// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Drives the native pattern objects through their function tables and checks that each call reaches the managed provider with the same values.</summary>
public sealed class UiaPatternTests
{
    /// <summary>The index of <c>GetPatternProvider</c> in <c>IRawElementProviderSimple</c>.</summary>
    private const int PatternMethod = 1;

    /// <summary>The third method of a pattern interface.</summary>
    private const int ThirdMethod = 2;

    /// <summary>The fourth method of a pattern interface.</summary>
    private const int FourthMethod = 3;

    /// <summary>The fifth method of a pattern interface.</summary>
    private const int FifthMethod = 4;

    /// <summary>The sixth method of a pattern interface.</summary>
    private const int SixthMethod = 5;

    /// <summary>The seventh method of a pattern interface.</summary>
    private const int SeventhMethod = 6;

    /// <summary>The eighth method of a pattern interface.</summary>
    private const int EighthMethod = 7;

    /// <summary>The ninth method of a pattern interface.</summary>
    private const int NinthMethod = 8;

    /// <summary>A row and a column of the test grid.</summary>
    private const int GridPosition = 2;

    /// <summary>The time that the test waits for the window to be idle.</summary>
    private const int IdleTime = 250;

    /// <summary>The horizontal and the vertical amount of the scroll call.</summary>
    private const int ScrollAmounts = 1;

    /// <summary>The first number of the geometry calls.</summary>
    private const double FirstNumber = 1.5;

    /// <summary>The second number of the geometry calls.</summary>
    private const double SecondNumber = 2.5;

    /// <summary>Verifies that a pattern that the provider does not offer, or whose provider does not implement the interface, gives a null object.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task MissingPatternsGiveNothing()
    {
        var (bridge, element, provider, _) = Create();
        provider.Patterns.Clear();
        provider.Patterns[InvokePatternIdentifiers.Pattern.Id] = new();
        await Assert.That(UiaCalls.GetWith(element, PatternMethod, TogglePatternIdentifiers.Pattern.Id, out nint missing)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(element, PatternMethod, InvokePatternIdentifiers.Pattern.Id, out nint wrong)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(element, PatternMethod, 0, out nint unknown)).IsEqualTo(OleConstants.Ok);
        await Assert.That(missing).IsEqualTo((nint)0);
        await Assert.That(wrong).IsEqualTo((nint)0);
        await Assert.That(unknown).IsEqualTo((nint)0);
        await Assert.That(bridge).IsNotNull();
    }

    /// <summary>Verifies the invoke, toggle, value and expand collapse patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InvokeToggleValueAndExpandCollapse()
    {
        var (_, element, provider, patterns) = Create();
        var invoke = Pattern(element, InvokePatternIdentifiers.Pattern.Id);
        var toggle = Pattern(element, TogglePatternIdentifiers.Pattern.Id);
        var value = Pattern(element, ValuePatternIdentifiers.Pattern.Id);
        var expand = Pattern(element, ExpandCollapsePatternIdentifiers.Pattern.Id);
        await Assert.That(UiaCalls.Call(invoke, 0)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(toggle, 0)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(toggle, 1, out int state)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.CallText(value, 0, "new text")).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(value, 1, out nint text)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(value, ThirdMethod, out int readOnly)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(expand, 0)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(expand, 1)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(expand, ThirdMethod, out int expanded)).IsEqualTo(OleConstants.Ok);
        await Assert.That(patterns.Log).IsEquivalentTo(["invoke", "toggle", "value new text", "expand", "collapse"]);
        await Assert.That(state).IsEqualTo((int)ToggleState.Indeterminate);
        await Assert.That(System.Runtime.InteropServices.Marshal.PtrToStringBSTR(text)).IsEqualTo(patterns.Value);
        await Assert.That(readOnly).IsEqualTo(1);
        await Assert.That(expanded).IsEqualTo((int)ExpandCollapseState.PartiallyExpanded);
        System.Runtime.InteropServices.Marshal.FreeBSTR(text);
        await Assert.That(provider.Log).Contains($"pattern {InvokePatternIdentifiers.Pattern.Id}");
    }

    /// <summary>Verifies the range value pattern.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RangeValue()
    {
        var (_, element, _, patterns) = Create();
        var range = Pattern(element, RangeValuePatternIdentifiers.Pattern.Id);
        await Assert.That(UiaCalls.Call(range, 0, FirstNumber)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, 1, out double value)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, ThirdMethod, out int readOnly)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, FourthMethod, out double maximum)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, FifthMethod, out double minimum)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, SixthMethod, out double large)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(range, SeventhMethod, out double small)).IsEqualTo(OleConstants.Ok);
        await Assert.That(patterns.Log).IsEquivalentTo([$"range {FirstNumber}"]);
        await Assert.That(value).IsEqualTo(((System.Windows.Automation.Provider.IRangeValueProvider)patterns).Value);
        await Assert.That(readOnly).IsEqualTo(1);
        await Assert.That(maximum).IsEqualTo(patterns.Maximum);
        await Assert.That(minimum).IsEqualTo(patterns.Minimum);
        await Assert.That(large).IsEqualTo(patterns.LargeChange);
        await Assert.That(small).IsEqualTo(patterns.SmallChange);
    }

    /// <summary>Verifies the selection and selection item patterns, including the arrays and the provider that they hand out.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task SelectionAndSelectionItem()
    {
        var (bridge, element, _, patterns) = Create();
        FakeUiaElement container = new();
        patterns.Element = container;
        var selection = Pattern(element, SelectionPatternIdentifiers.Pattern.Id);
        var item = Pattern(element, SelectionItemPatternIdentifiers.Pattern.Id);
        var services = (FakeUiaServices)bridge.Services;
        await Assert.That(UiaCalls.Get(selection, 0, out nint selected)).IsEqualTo(OleConstants.Ok);
        await Assert.That(services.ReadPointers(selected)).IsEquivalentTo([bridge.Wrap(container).Acquire(UiaElementVtables.SimpleIid)]);
        await Assert.That(UiaCalls.Get(selection, 1, out int multiple)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(selection, ThirdMethod, out int required)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(item, 0)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(item, 1)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(item, ThirdMethod)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(item, FourthMethod, out int isSelected)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(item, FifthMethod, out nint owner)).IsEqualTo(OleConstants.Ok);
        await Assert.That(multiple).IsEqualTo(1);
        await Assert.That(required).IsEqualTo(0);
        await Assert.That(isSelected).IsEqualTo(1);
        await Assert.That(owner).IsEqualTo(bridge.Wrap(container).Acquire(UiaElementVtables.SimpleIid));
        await Assert.That(patterns.Log).IsEquivalentTo(["select", "add", "remove"]);
        services.FreeArray(selected);
    }

    /// <summary>Verifies the scroll and scroll item patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ScrollAndScrollItem()
    {
        var (_, element, _, patterns) = Create();
        var scroll = Pattern(element, ScrollPatternIdentifiers.Pattern.Id);
        var item = Pattern(element, ScrollItemPatternIdentifiers.Pattern.Id);
        await Assert.That(UiaCalls.Call(scroll, 0, ScrollAmounts, (int)ScrollAmount.SmallIncrement)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(scroll, 1, FirstNumber, SecondNumber)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(scroll, ThirdMethod, out double horizontal)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(scroll, FourthMethod, out double vertical)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(scroll, FifthMethod, out double horizontalSize)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(scroll, SixthMethod, out double verticalSize)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(scroll, SeventhMethod, out int horizontallyScrollable)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(scroll, EighthMethod, out int verticallyScrollable)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(item, 0)).IsEqualTo(OleConstants.Ok);
        await Assert.That(patterns.Log).IsEquivalentTo([$"scroll {ScrollAmount.SmallDecrement} {ScrollAmount.SmallIncrement}", $"percent {FirstNumber} {SecondNumber}", "into view"]);
        await Assert.That(horizontal).IsEqualTo(patterns.HorizontalScrollPercent);
        await Assert.That(vertical).IsEqualTo(patterns.VerticalScrollPercent);
        await Assert.That(horizontalSize).IsEqualTo(patterns.HorizontalViewSize);
        await Assert.That(verticalSize).IsEqualTo(patterns.VerticalViewSize);
        await Assert.That(horizontallyScrollable).IsEqualTo(0);
        await Assert.That(verticallyScrollable).IsEqualTo(1);
    }

    /// <summary>Verifies the grid, grid item, table and table item patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GridAndTable()
    {
        var (bridge, element, _, patterns) = Create();
        FakeUiaElement cell = new();
        patterns.Element = cell;
        var services = (FakeUiaServices)bridge.Services;
        var grid = Pattern(element, GridPatternIdentifiers.Pattern.Id);
        var gridItem = Pattern(element, GridItemPatternIdentifiers.Pattern.Id);
        var table = Pattern(element, TablePatternIdentifiers.Pattern.Id);
        var tableItem = Pattern(element, TableItemPatternIdentifiers.Pattern.Id);
        var expected = bridge.Wrap(cell).Acquire(UiaElementVtables.SimpleIid);
        await Assert.That(UiaCalls.GetWith(grid, 0, GridPosition, GridPosition + 1, out nint found)).IsEqualTo(OleConstants.Ok);
        await Assert.That(found).IsEqualTo(expected);
        await Assert.That(UiaCalls.Get(grid, 1, out int rows)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(grid, ThirdMethod, out int columns)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(gridItem, 0, out int row)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(gridItem, 1, out int column)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(gridItem, ThirdMethod, out int rowSpan)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(gridItem, FourthMethod, out int columnSpan)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(gridItem, FifthMethod, out nint containing)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(table, 0, out nint rowHeaders)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(table, 1, out nint columnHeaders)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(table, ThirdMethod, out int major)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(tableItem, 0, out nint rowItems)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(tableItem, 1, out nint columnItems)).IsEqualTo(OleConstants.Ok);
        await Assert.That(patterns.Log).IsEquivalentTo([$"item {GridPosition} {GridPosition + 1}"]);
        await Assert.That((rows, columns, row, column, rowSpan, columnSpan)).IsEqualTo((patterns.RowCount, patterns.ColumnCount, patterns.Row, patterns.Column, patterns.RowSpan, patterns.ColumnSpan));
        await Assert.That(containing).IsEqualTo(expected);
        await Assert.That(services.ReadPointers(rowHeaders)).IsEquivalentTo([expected, expected]);
        await Assert.That(services.VectorLength(columnHeaders)).IsEqualTo(0);
        await Assert.That(columnHeaders).IsNotEqualTo((nint)0);
        await Assert.That(major).IsEqualTo((int)RowOrColumnMajor.ColumnMajor);
        await Assert.That(services.ReadPointers(rowItems)).IsEquivalentTo([expected]);
        await Assert.That(columnItems).IsEqualTo((nint)0);
        services.FreeArray(rowHeaders);
        services.FreeArray(columnHeaders);
        services.FreeArray(rowItems);
    }

    /// <summary>Verifies the window and transform patterns.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WindowAndTransform()
    {
        var (_, element, _, patterns) = Create();
        var window = Pattern(element, WindowPatternIdentifiers.Pattern.Id);
        var transform = Pattern(element, TransformPatternIdentifiers.Pattern.Id);
        await Assert.That(UiaCalls.Call(window, 0, (int)WindowVisualState.Minimized)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(window, 1)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.GetWith(window, ThirdMethod, IdleTime, out int idle)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(window, FourthMethod, out int maximizable)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(window, FifthMethod, out int minimizable)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(window, SixthMethod, out int modal)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(window, SeventhMethod, out int visualState)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(window, EighthMethod, out int interaction)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(window, NinthMethod, out int topmost)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(transform, 0, FirstNumber, SecondNumber)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(transform, 1, SecondNumber, FirstNumber)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Call(transform, ThirdMethod, FirstNumber)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(transform, FourthMethod, out int canMove)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(transform, FifthMethod, out int canResize)).IsEqualTo(OleConstants.Ok);
        await Assert.That(UiaCalls.Get(transform, SixthMethod, out int canRotate)).IsEqualTo(OleConstants.Ok);
        await Assert.That(patterns.Log).IsEquivalentTo(
        [
            $"state {WindowVisualState.Minimized}",
            "close",
            $"idle {IdleTime}",
            $"move {FirstNumber} {SecondNumber}",
            $"resize {SecondNumber} {FirstNumber}",
            $"rotate {FirstNumber}",
        ]);
        await Assert.That((idle, maximizable, minimizable, modal, topmost)).IsEqualTo((1, 1, 0, 1, 1));
        await Assert.That((visualState, interaction)).IsEqualTo(((int)WindowVisualState.Maximized, (int)WindowInteractionState.BlockedByModalWindow));
        await Assert.That((canMove, canResize, canRotate)).IsEqualTo((1, 0, 1));
    }

    /// <summary>Creates a bridge, an element whose provider offers every pattern and the pattern provider.</summary>
    /// <returns>The bridge, the element interface pointer, the element provider and the pattern provider.</returns>
    private static (UiaBridge Bridge, nint Element, FakeUiaElement Provider, FakeUiaPatterns Patterns) Create()
    {
        UiaBridge bridge = new(new FakeUiaServices(), new InlineUiaThread());
        FakeUiaElement provider = new();
        FakeUiaPatterns patterns = new();
        AddAll(provider, patterns);
        return (bridge, bridge.Wrap(provider).Acquire(UiaElementVtables.SimpleIid), provider, patterns);
    }

    /// <summary>Registers one provider for every pattern that the bridge wraps.</summary>
    /// <param name="provider">The element provider.</param>
    /// <param name="patterns">The pattern provider.</param>
    private static void AddAll(FakeUiaElement provider, FakeUiaPatterns patterns)
    {
        AutomationPattern[] all =
        [
            InvokePatternIdentifiers.Pattern,
            TogglePatternIdentifiers.Pattern,
            ValuePatternIdentifiers.Pattern,
            RangeValuePatternIdentifiers.Pattern,
            SelectionPatternIdentifiers.Pattern,
            SelectionItemPatternIdentifiers.Pattern,
            ExpandCollapsePatternIdentifiers.Pattern,
            ScrollPatternIdentifiers.Pattern,
            ScrollItemPatternIdentifiers.Pattern,
            GridPatternIdentifiers.Pattern,
            GridItemPatternIdentifiers.Pattern,
            TablePatternIdentifiers.Pattern,
            TableItemPatternIdentifiers.Pattern,
            WindowPatternIdentifiers.Pattern,
            TransformPatternIdentifiers.Pattern,
        ];
        foreach (var pattern in all)
        {
            provider.Patterns[pattern.Id] = patterns;
        }
    }

    /// <summary>Gets a pattern object from an element.</summary>
    /// <param name="element">The element interface pointer.</param>
    /// <param name="patternId">The pattern identifier.</param>
    /// <returns>The pattern interface pointer.</returns>
    private static nint Pattern(nint element, int patternId)
    {
        _ = UiaCalls.GetWith(element, PatternMethod, patternId, out nint pattern);
        return pattern;
    }
}
