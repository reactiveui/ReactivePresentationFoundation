// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Automation/TextRangeProviderWrapper.cs.

using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>The managed side of the native text range of a managed text range provider.</summary>
/// <remarks>
/// Every method here runs on the thread of the provider. Ranges that native code passes in are unwrapped to the managed ranges they stand for,
/// as <c>TextRangeProviderWrapper</c> does.
/// </remarks>
/// <param name="bridge">The bridge that owns the range.</param>
/// <param name="range">The managed range.</param>
internal sealed unsafe class UiaTextRange(UiaBridge bridge, ITextRangeProvider range) : IUiaTarget
{
    /// <inheritdoc/>
    public UiaBridge Bridge { get; } = bridge;

    /// <summary>Gets the managed range.</summary>
    internal ITextRangeProvider Range { get; } = range;

    /// <summary>Finds the managed range behind a native text range that was handed out by a bridge.</summary>
    /// <param name="pointer">The <c>ITextRangeProvider</c> pointer.</param>
    /// <returns>The managed range.</returns>
    /// <exception cref="ArgumentException">The pointer is not a text range of this bridge.</exception>
    internal static ITextRangeProvider Unwrap(nint pointer) =>
        UiaComObject.IsOwned(pointer) && UiaComObject.Resolve<UiaTextRange>(pointer) is { } wrapper
            ? wrapper.Range
            : throw new ArgumentException("The range is not a text range of this bridge.", nameof(pointer));

    /// <summary>Opens the context menu of the range.</summary>
    /// <exception cref="NotSupportedException">The range does not implement <see cref="ITextRangeContextMenuProvider"/>: <c>ITextRangeProvider</c> of WPF has no such method.</exception>
    internal void ShowContextMenu()
    {
        if (Range is not ITextRangeContextMenuProvider menu)
        {
            throw new NotSupportedException("The managed text range provider cannot show a context menu.");
        }

        menu.ShowContextMenu();
    }

    /// <summary>Copies the range.</summary>
    /// <returns>The <c>ITextRangeProvider</c> pointer of the copy, which the receiver releases.</returns>
    internal nint Clone() => Bridge.RangePointer(Range.Clone());

    /// <summary>Tells whether another range covers the same text.</summary>
    /// <param name="other">The <c>ITextRangeProvider</c> pointer of the other range.</param>
    /// <returns><see langword="true"/> when both ranges have the same endpoints.</returns>
    internal bool Compare(nint other) => Range.Compare(Unwrap(other));

    /// <summary>Compares an endpoint of the range with an endpoint of another range.</summary>
    /// <param name="comparison">The endpoint, the other range and its endpoint.</param>
    /// <returns>Less than zero, zero or more than zero.</returns>
    internal int CompareEndpoints((int Endpoint, nint Target, int TargetEndpoint) comparison) =>
        Range.CompareEndpoints((TextPatternRangeEndpoint)comparison.Endpoint, Unwrap(comparison.Target), (TextPatternRangeEndpoint)comparison.TargetEndpoint);

    /// <summary>Expands the range to the text unit that encloses it.</summary>
    /// <param name="unit">The <c>TextUnit</c>.</param>
    internal void ExpandToEnclosingUnit(int unit) => Range.ExpandToEnclosingUnit((TextUnit)unit);

    /// <summary>Finds the first part of the range that has an attribute value.</summary>
    /// <param name="query">The attribute, the value and the direction.</param>
    /// <returns>The <c>ITextRangeProvider</c> pointer of the found range, which the receiver releases, or zero.</returns>
    internal nint FindAttribute((int Attribute, UiaVariant Value, bool Backward) query) =>
        Bridge.RangePointer(Range.FindAttribute(query.Attribute, UiaValueConverter.Read(Bridge.Services, query.Value)!, query.Backward));

    /// <summary>Finds text in the range.</summary>
    /// <param name="query">The <c>BSTR</c> of the text, the direction and whether to ignore the case.</param>
    /// <returns>The <c>ITextRangeProvider</c> pointer of the found range, which the receiver releases, or zero.</returns>
    internal nint FindText((nint Text, bool Backward, bool IgnoreCase) query) =>
        Bridge.RangePointer(Range.FindText(Bridge.Services.ReadString(query.Text) ?? string.Empty, query.Backward, query.IgnoreCase));

    /// <summary>Reads the value of a text attribute as a variant, with the reserved values of UI Automation for mixed and unsupported values.</summary>
    /// <param name="attribute">The attribute identifier.</param>
    /// <returns>The variant, which the receiver clears.</returns>
    internal UiaVariant ReadAttribute(int attribute)
    {
        UiaVariant variant = default;
        UiaValueConverter.WriteAttribute(Bridge, Range.GetAttributeValue(attribute), &variant);
        return variant;
    }

    /// <summary>Reads the rectangles that the range takes on the screen.</summary>
    /// <returns>The <c>SAFEARRAY</c> of doubles in screen pixels (left, top, width and height of each rectangle), which the receiver frees.</returns>
    internal nint ReadRectangles() => Bridge.DoubleArray(Range.GetBoundingRectangles() ?? []);

    /// <summary>Reads the element that encloses the range.</summary>
    /// <returns>The <c>IRawElementProviderSimple</c> pointer, which the receiver releases, or zero.</returns>
    internal nint ReadEnclosingElement() => Bridge.Pointer(Range.GetEnclosingElement(), UiaElementVtables.SimpleIid);

    /// <summary>Reads the text of the range.</summary>
    /// <param name="maxLength">The most characters to return, or minus one for all.</param>
    /// <returns>The <c>BSTR</c>, which the receiver frees.</returns>
    internal nint ReadText(int maxLength) => Range.GetText(maxLength) is { } text ? Bridge.Services.AllocateString(text) : 0;

    /// <summary>Moves the range by text units.</summary>
    /// <param name="move">The <c>TextUnit</c> and the number of units.</param>
    /// <returns>The number of units that the range moved.</returns>
    internal int Move((int Unit, int Count) move) => Range.Move((TextUnit)move.Unit, move.Count);

    /// <summary>Moves an endpoint of the range by text units.</summary>
    /// <param name="move">The endpoint, the <c>TextUnit</c> and the number of units.</param>
    /// <returns>The number of units that the endpoint moved.</returns>
    internal int MoveEndpointByUnit((int Endpoint, int Unit, int Count) move) =>
        Range.MoveEndpointByUnit((TextPatternRangeEndpoint)move.Endpoint, (TextUnit)move.Unit, move.Count);

    /// <summary>Moves an endpoint of the range to an endpoint of another range.</summary>
    /// <param name="move">The endpoint, the other range and its endpoint.</param>
    internal void MoveEndpointByRange((int Endpoint, nint Target, int TargetEndpoint) move) =>
        Range.MoveEndpointByRange((TextPatternRangeEndpoint)move.Endpoint, Unwrap(move.Target), (TextPatternRangeEndpoint)move.TargetEndpoint);

    /// <summary>Selects the range.</summary>
    internal void Select() => Range.Select();

    /// <summary>Adds the range to the selection.</summary>
    internal void AddToSelection() => Range.AddToSelection();

    /// <summary>Removes the range from the selection.</summary>
    internal void RemoveFromSelection() => Range.RemoveFromSelection();

    /// <summary>Scrolls the range into view.</summary>
    /// <param name="alignToTop"><see langword="true"/> to align the range with the top of the view.</param>
    internal void ScrollIntoView(bool alignToTop) => Range.ScrollIntoView(alignToTop);

    /// <summary>Reads the elements that the range contains.</summary>
    /// <returns>The <c>SAFEARRAY</c> of <c>IRawElementProviderSimple</c> pointers, which the receiver frees, or zero.</returns>
    internal nint ReadChildren() => Bridge.ElementArray(Range.GetChildren());
}
