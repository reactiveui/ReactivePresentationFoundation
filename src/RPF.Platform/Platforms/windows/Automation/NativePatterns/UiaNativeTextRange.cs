// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation/Provider/ITextRangeProvider.cs.

using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using RPF.Platform.Windows.Interop;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ITextRangeProvider"/> over a native <c>ITextRangeProvider</c>, and its <c>ShowContextMenu</c> when the native range implements <c>ITextRangeProvider2</c>.</summary>
/// <remarks>
/// <para>
/// The ranges that this range takes as arguments must be native ranges too, because a native provider can only compare and move between its own ranges.
/// Attribute values cross as <c>VARIANT</c>s: <c>FindAttribute</c> passes the value by value, which is 16 bytes on the stack on 32-bit Windows and the address of a copy
/// on x64 and ARM64. The reserved objects of UI Automation become <see cref="System.Windows.Automation.TextPatternIdentifiers.MixedAttributeValue"/> and
/// <see cref="System.Windows.Automation.AutomationElementIdentifiers.NotSupported"/>.
/// </para>
/// <para>WPF reaches the same interface through a runtime callable wrapper; this class keeps the managed contract without built-in COM interop.</para>
/// </remarks>
internal sealed unsafe class UiaNativeTextRange : ITextRangeProvider, ITextRangeContextMenuProvider
{
    /// <summary>The slot of <c>ITextRangeProvider::Clone</c>.</summary>
    private const int CloneSlot = 3;

    /// <summary>The slot of <c>ITextRangeProvider::Compare</c>.</summary>
    private const int CompareSlot = 4;

    /// <summary>The slot of <c>ITextRangeProvider::CompareEndpoints</c>.</summary>
    private const int CompareEndpointsSlot = 5;

    /// <summary>The slot of <c>ITextRangeProvider::ExpandToEnclosingUnit</c>.</summary>
    private const int ExpandSlot = 6;

    /// <summary>The slot of <c>ITextRangeProvider::FindAttribute</c>.</summary>
    private const int FindAttributeSlot = 7;

    /// <summary>The slot of <c>ITextRangeProvider::FindText</c>.</summary>
    private const int FindTextSlot = 8;

    /// <summary>The slot of <c>ITextRangeProvider::GetAttributeValue</c>.</summary>
    private const int AttributeSlot = 9;

    /// <summary>The slot of <c>ITextRangeProvider::GetBoundingRectangles</c>.</summary>
    private const int RectanglesSlot = 10;

    /// <summary>The slot of <c>ITextRangeProvider::GetEnclosingElement</c>.</summary>
    private const int EnclosingSlot = 11;

    /// <summary>The slot of <c>ITextRangeProvider::GetText</c>.</summary>
    private const int TextSlot = 12;

    /// <summary>The slot of <c>ITextRangeProvider::Move</c>.</summary>
    private const int MoveSlot = 13;

    /// <summary>The slot of <c>ITextRangeProvider::MoveEndpointByUnit</c>.</summary>
    private const int MoveEndpointSlot = 14;

    /// <summary>The slot of <c>ITextRangeProvider::MoveEndpointByRange</c>.</summary>
    private const int MoveByRangeSlot = 15;

    /// <summary>The slot of <c>ITextRangeProvider::Select</c>.</summary>
    private const int SelectSlot = 16;

    /// <summary>The slot of <c>ITextRangeProvider::AddToSelection</c>.</summary>
    private const int AddSlot = 17;

    /// <summary>The slot of <c>ITextRangeProvider::RemoveFromSelection</c>.</summary>
    private const int RemoveSlot = 18;

    /// <summary>The slot of <c>ITextRangeProvider::ScrollIntoView</c>.</summary>
    private const int ScrollSlot = 19;

    /// <summary>The slot of <c>ITextRangeProvider::GetChildren</c>.</summary>
    private const int ChildrenSlot = 20;

    /// <summary>The slot of <c>ITextRangeProvider2::ShowContextMenu</c>.</summary>
    private const int ContextMenuSlot = 21;

    /// <summary>The native range.</summary>
    private readonly UiaNativePattern _pattern;

    /// <summary>Whether the platform passes a <c>VARIANT</c> by value on the stack.</summary>
    private readonly bool _inlineVariant;

    /// <summary>Initializes a new instance of the <see cref="UiaNativeTextRange"/> class.</summary>
    /// <param name="pattern">The native range.</param>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    internal UiaNativeTextRange(UiaNativePattern pattern, bool inlineVariant)
    {
        _pattern = pattern;
        _inlineVariant = inlineVariant;
    }

    /// <summary>Gets the <c>ITextRangeProvider</c> pointer, which stays valid while this instance lives.</summary>
    internal nint Pointer => _pattern.Pointer;

    /// <inheritdoc/>
    public ITextRangeProvider Clone() => Adopt(_pattern.GetPointer(CloneSlot))!;

    /// <inheritdoc/>
    public bool Compare(ITextRangeProvider range) => ReadComparison(PointerOf(range, nameof(range))) != 0;

    /// <inheritdoc/>
    public int CompareEndpoints(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var other = PointerOf(targetRange, nameof(targetRange));
        var comparison = 0;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, int, nint, int, int*, int>)_pattern.Slot(CompareEndpointsSlot))(
            Pointer,
            (int)endpoint,
            other,
            (int)targetEndpoint,
            &comparison));
        return comparison;
    }

    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit) => _pattern.CallInt(ExpandSlot, (int)unit);

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The value has no <c>VARIANT</c> form that a native provider can read.</exception>
    public ITextRangeProvider FindAttribute(int attribute, object value, bool backward)
    {
        UiaVariant variant = default;
        if (!UiaValueConverter.WriteNative(_pattern.Services, value, &variant))
        {
            throw new ArgumentException("The value cannot be passed to a native text range.", nameof(value));
        }

        nint found = 0;
        int result;
        try
        {
            var function = _pattern.Slot(FindAttributeSlot);
            var flag = backward ? 1 : 0;
            if (_inlineVariant)
            {
                result = ((delegate* unmanaged[Stdcall]<nint, int, UiaVariantInline, int, nint*, int>)function)(Pointer, attribute, UiaVariantInline.Narrow(variant), flag, &found);
            }
            else
            {
                var copy = variant;
                result = ((delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int, nint*, int>)function)(Pointer, attribute, &copy, flag, &found);
            }
        }
        finally
        {
            _pattern.Services.ClearVariant(&variant);
        }

        UiaNativePattern.Check(result);
        return Adopt(found)!;
    }

    /// <inheritdoc/>
    public ITextRangeProvider FindText(string text, bool backward, bool ignoreCase)
    {
        var services = _pattern.Services;
        var value = services.AllocateString(text);
        nint found = 0;
        int result;
        try
        {
            result = ((delegate* unmanaged[Stdcall]<nint, nint, int, int, nint*, int>)_pattern.Slot(FindTextSlot))(Pointer, value, backward ? 1 : 0, ignoreCase ? 1 : 0, &found);
        }
        finally
        {
            services.FreeString(value);
        }

        UiaNativePattern.Check(result);
        return Adopt(found)!;
    }

    /// <inheritdoc/>
    public object GetAttributeValue(int attribute)
    {
        UiaVariant variant = default;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, int, UiaVariant*, int>)_pattern.Slot(AttributeSlot))(Pointer, attribute, &variant));
        try
        {
            return UiaValueConverter.ReadNative(_pattern.Services, variant, _inlineVariant)!;
        }
        finally
        {
            _pattern.Services.ClearVariant(&variant);
        }
    }

    /// <inheritdoc/>
    public double[] GetBoundingRectangles() => _pattern.GetDoubles(RectanglesSlot)!;

    /// <inheritdoc/>
    public IRawElementProviderSimple GetEnclosingElement()
    {
        var element = _pattern.GetPointer(EnclosingSlot);
        return element == 0 ? null! : UiaNativeProvider.Wrap(_pattern.Services, element);
    }

    /// <inheritdoc/>
    public string GetText(int maxLength) => _pattern.GetStringWith(TextSlot, maxLength);

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count)
    {
        var moved = 0;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, int, int, int*, int>)_pattern.Slot(MoveSlot))(Pointer, (int)unit, count, &moved));
        return moved;
    }

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        var moved = 0;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, int, int, int, int*, int>)_pattern.Slot(MoveEndpointSlot))(Pointer, (int)endpoint, (int)unit, count, &moved));
        return moved;
    }

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var other = PointerOf(targetRange, nameof(targetRange));
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, int, nint, int, int>)_pattern.Slot(MoveByRangeSlot))(Pointer, (int)endpoint, other, (int)targetEndpoint));
    }

    /// <inheritdoc/>
    public void Select() => _pattern.Call(SelectSlot);

    /// <inheritdoc/>
    public void AddToSelection() => _pattern.Call(AddSlot);

    /// <inheritdoc/>
    public void RemoveFromSelection() => _pattern.Call(RemoveSlot);

    /// <inheritdoc/>
    public void ScrollIntoView(bool alignToTop) => _pattern.CallInt(ScrollSlot, alignToTop ? 1 : 0);

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetChildren() => _pattern.GetProviders(ChildrenSlot)!;

    /// <inheritdoc/>
    /// <exception cref="NotSupportedException">The native range does not implement <c>ITextRangeProvider2</c>.</exception>
    public void ShowContextMenu()
    {
        using var second = _pattern.Query(UiaTextRangePattern.Iid2) ?? throw new NotSupportedException("The native text range cannot show a context menu.");
        second.Call(ContextMenuSlot);
    }

    /// <summary>Wraps a native range whose reference the caller hands over.</summary>
    /// <param name="services">The operating system services.</param>
    /// <param name="pointer">The <c>ITextRangeProvider</c> pointer, or zero.</param>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    /// <returns>The managed range, or null for zero.</returns>
    internal static UiaNativeTextRange? Adopt(IUiaServices services, nint pointer, bool inlineVariant) =>
        pointer == 0 ? null : new(UiaNativePattern.Adopt(services, pointer), inlineVariant);

    /// <summary>Reads a <c>SAFEARRAY</c> of native ranges that a native provider returned, and destroys it.</summary>
    /// <param name="pattern">The native pattern that returned the array.</param>
    /// <param name="array">The array, or zero.</param>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    /// <returns>The ranges, or null for zero; an element that is not a text range stays null.</returns>
    internal static ITextRangeProvider[]? ReadArray(UiaNativePattern pattern, nint array, bool inlineVariant)
    {
        if (array == 0)
        {
            return null;
        }

        var services = pattern.Services;
        try
        {
            var ranges = new ITextRangeProvider[services.VectorLength(array)];
            var data = (nint*)services.AccessVector(array);
            if (data is null)
            {
                return ranges;
            }

            for (var index = 0; index < ranges.Length; index++)
            {
                if (data[index] != 0 && ComClient.QueryInterface(data[index], UiaTextRangePattern.Iid, out var range) >= 0)
                {
                    ranges[index] = Adopt(services, range, inlineVariant)!;
                }
            }

            services.UnaccessVector(array);
            return ranges;
        }
        finally
        {
            pattern.Destroy(array, UiaConstants.VtUnknown);
        }
    }

    /// <summary>Adds a reference to the native range for a caller that hands it on.</summary>
    /// <returns>The <c>ITextRangeProvider</c> pointer, which the caller releases.</returns>
    internal nint Acquire()
    {
        _ = ComClient.AddRef(Pointer);
        return Pointer;
    }

    /// <summary>Gets the native pointer of a range that is passed to the native range.</summary>
    /// <param name="range">The range.</param>
    /// <param name="name">The name of the parameter.</param>
    /// <returns>The <c>ITextRangeProvider</c> pointer.</returns>
    /// <exception cref="ArgumentException">The range is not a native range.</exception>
    private static nint PointerOf(ITextRangeProvider range, string name) =>
        range is UiaNativeTextRange native ? native.Pointer : throw new ArgumentException("The range is not a range of a native text provider.", name);

    /// <summary>Calls <c>ITextRangeProvider::Compare</c>.</summary>
    /// <param name="other">The <c>ITextRangeProvider</c> pointer of the other range.</param>
    /// <returns>The <c>BOOL</c> that tells whether the ranges cover the same text.</returns>
    private int ReadComparison(nint other)
    {
        var same = 0;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, nint, int*, int>)_pattern.Slot(CompareSlot))(Pointer, other, &same));
        return same;
    }

    /// <summary>Wraps a native range that a call of this range returned, with the calling convention of this range.</summary>
    /// <param name="pointer">The <c>ITextRangeProvider</c> pointer, whose reference is handed over, or zero.</param>
    /// <returns>The managed range, or null for zero.</returns>
    private UiaNativeTextRange? Adopt(nint pointer) => Adopt(_pattern.Services, pointer, _inlineVariant);
}
