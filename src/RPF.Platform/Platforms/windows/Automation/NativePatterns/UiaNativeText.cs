// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationProvider/System/Windows/Automation/Provider/ITextProvider.cs.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ITextProvider"/> over a native <c>ITextProvider</c>; the ranges it returns are <see cref="UiaNativeTextRange"/> instances.</summary>
/// <remarks>Elements that are passed to the native provider must be managed views of native providers, because a native provider cannot read a managed element.</remarks>
internal sealed unsafe class UiaNativeText : ITextProvider
{
    /// <summary>The slot of <c>ITextProvider::GetSelection</c>.</summary>
    private const int SelectionSlot = 3;

    /// <summary>The slot of <c>ITextProvider::GetVisibleRanges</c>.</summary>
    private const int VisibleSlot = 4;

    /// <summary>The slot of <c>ITextProvider::RangeFromChild</c>.</summary>
    private const int FromChildSlot = 5;

    /// <summary>The slot of <c>ITextProvider::RangeFromPoint</c>.</summary>
    private const int FromPointSlot = 6;

    /// <summary>The slot of <c>ITextProvider::get_DocumentRange</c>.</summary>
    private const int DocumentSlot = 7;

    /// <summary>The slot of <c>ITextProvider::get_SupportedTextSelection</c>.</summary>
    private const int SupportedSlot = 8;

    /// <summary>The slot of <c>ITextProvider2::RangeFromAnnotation</c>.</summary>
    private const int FromAnnotationSlot = 9;

    /// <summary>The slot of <c>ITextProvider2::GetCaretRange</c>.</summary>
    private const int CaretSlot = 10;

    /// <summary>The native text provider.</summary>
    private readonly UiaNativePattern _pattern;

    /// <summary>Whether the platform passes a <c>VARIANT</c> by value on the stack.</summary>
    private readonly bool _inlineVariant;

    /// <summary>Initializes a new instance of the <see cref="UiaNativeText"/> class.</summary>
    /// <param name="pattern">The native text provider; it is an <c>ITextProvider2</c> pointer when <see cref="UiaNativeText2"/> uses this instance.</param>
    /// <param name="inlineVariant"><see langword="true"/> for the calling convention of 32-bit Windows.</param>
    internal UiaNativeText(UiaNativePattern pattern, bool inlineVariant)
    {
        _pattern = pattern;
        _inlineVariant = inlineVariant;
    }

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => Range(_pattern.GetPointer(DocumentSlot))!;

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => (SupportedTextSelection)_pattern.GetInt(SupportedSlot);

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() => UiaNativeTextRange.ReadArray(_pattern, _pattern.GetPointer(SelectionSlot), _inlineVariant)!;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() => UiaNativeTextRange.ReadArray(_pattern, _pattern.GetPointer(VisibleSlot), _inlineVariant)!;

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">The element is not a view of a native provider, or the native provider refused it.</exception>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) => RangeWithElement(FromChildSlot, childElement, nameof(childElement))!;

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point screenLocation)
    {
        nint range = 0;
        UiaPoint point = new() { X = screenLocation.X, Y = screenLocation.Y };
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, UiaPoint, nint*, int>)_pattern.Slot(FromPointSlot))(_pattern.Pointer, point, &range));
        return Range(range)!;
    }

    /// <summary>Wraps the text pattern object of a native provider, with the caret and annotation members when it implements <c>ITextProvider2</c>.</summary>
    /// <param name="pattern">The <c>ITextProvider</c> of the native object.</param>
    /// <returns>A <see cref="UiaNativeText2"/> when the object implements <c>ITextProvider2</c>, otherwise a <see cref="UiaNativeText"/>.</returns>
    internal static ITextProvider Create(UiaNativePattern pattern)
    {
        var inline = UiaNativePattern.PassesVariantInline;
        if (pattern.Query(UiaTextPattern.Iid2) is not { } second)
        {
            return new UiaNativeText(pattern, inline);
        }

        pattern.Dispose();
        return new UiaNativeText2(new(second, inline));
    }

    /// <summary>Calls <c>ITextProvider2::RangeFromAnnotation</c>; the pattern must be an <c>ITextProvider2</c> pointer.</summary>
    /// <param name="annotation">The annotation element.</param>
    /// <returns>The range, or null.</returns>
    /// <exception cref="ArgumentException">The element is not a view of a native provider, or the native provider refused it.</exception>
    internal ITextRangeProvider? RangeFromAnnotation(IRawElementProviderSimple annotation) => RangeWithElement(FromAnnotationSlot, annotation, nameof(annotation));

    /// <summary>Calls <c>ITextProvider2::GetCaretRange</c>; the pattern must be an <c>ITextProvider2</c> pointer.</summary>
    /// <param name="isActive">Receives whether the text has the keyboard focus.</param>
    /// <returns>The empty range at the caret, or null.</returns>
    internal ITextRangeProvider? GetCaretRange(out bool isActive)
    {
        var (active, range) = ReadCaret();
        isActive = active != 0;
        return Range(range);
    }

    /// <summary>Calls <c>ITextProvider2::GetCaretRange</c>.</summary>
    /// <returns>The <c>BOOL</c> that tells whether the text has the keyboard focus, and the <c>ITextRangeProvider</c> pointer, whose reference is handed over, or zero.</returns>
    private (int Active, nint Range) ReadCaret()
    {
        var active = 0;
        nint range = 0;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, int*, nint*, int>)_pattern.Slot(CaretSlot))(_pattern.Pointer, &active, &range));
        return (active, range);
    }

    /// <summary>Calls a method that takes an element and reads a range.</summary>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="element">The element, or null.</param>
    /// <param name="name">The name of the parameter.</param>
    /// <returns>The range, or null.</returns>
    private UiaNativeTextRange? RangeWithElement(int slot, IRawElementProviderSimple element, string name)
    {
        var pointer = UiaNativeProvider.PointerOf(element, name);
        nint range = 0;
        UiaNativePattern.Check(((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)_pattern.Slot(slot))(_pattern.Pointer, pointer, &range));
        return Range(range);
    }

    /// <summary>Wraps a range that the native provider returned.</summary>
    /// <param name="pointer">The <c>ITextRangeProvider</c> pointer, whose reference is handed over, or zero.</param>
    /// <returns>The managed range, or null for zero.</returns>
    private UiaNativeTextRange? Range(nint pointer) => UiaNativeTextRange.Adopt(_pattern.Services, pointer, _inlineVariant);
}
