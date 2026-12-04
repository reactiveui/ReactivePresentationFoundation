// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The text attributes of the element: the number of characters, the selection, the text of a range and the lines.</summary>
internal sealed partial class MacAccessibilityElement
{
    /// <inheritdoc />
    public override nint AccessibilityNumberOfCharacters
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityText.NumberOfCharacters(store, slot) : 0;
        set => base.AccessibilityNumberOfCharacters = value;
    }

    /// <inheritdoc />
    public override string? AccessibilitySelectedText
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityText.SelectedText(store, slot) : null;
        set => base.AccessibilitySelectedText = value;
    }

    /// <inheritdoc />
    public override NSRange AccessibilitySelectedTextRange
    {
        get => Resolve(out var store, out var slot) ? ToRange(MacAccessibilityText.SelectedRange(store, slot)) : new(0, 0);
        set => SetSelectedRange(value);
    }

    /// <inheritdoc />
    public override NSRange AccessibilityVisibleCharacterRange
    {
        get => Resolve(out var store, out var slot) ? ToRange(MacAccessibilityText.VisibleRange(store, slot)) : new(0, 0);
        set => base.AccessibilityVisibleCharacterRange = value;
    }

    /// <inheritdoc />
    public override nint AccessibilityInsertionPointLineNumber
    {
        get => Resolve(out var store, out var slot) ? MacAccessibilityText.InsertionPointLine(store, slot) : 0;
        set => base.AccessibilityInsertionPointLineNumber = value;
    }

    /// <inheritdoc />
    public override string? GetAccessibilityString(NSRange range) =>
        Resolve(out var store, out var slot) ? MacAccessibilityText.StringForRange(store, slot, range.Location, range.Length) : null;

    /// <inheritdoc />
    public override nint GetAccessibilityLine(nint index) =>
        Resolve(out var store, out var slot) ? MacAccessibilityText.LineForIndex(store, slot, index) : 0;

    /// <inheritdoc />
    public override NSRange GetAccessibilityRangeForLine(nint line) =>
        Resolve(out var store, out var slot) ? ToRange(MacAccessibilityText.RangeForLine(store, slot, line)) : new(0, 0);

    /// <inheritdoc />
    public override NSRange GetAccessibilityRange(nint index) =>
        Resolve(out var store, out var slot) ? ToRange(MacAccessibilityText.RangeForIndex(store, slot, index)) : new(0, 0);

    /// <summary>Converts a range of the rules to an <c>NSRange</c>.</summary>
    /// <param name="range">The location and length.</param>
    /// <returns>The range.</returns>
    private static NSRange ToRange((long Location, long Length) range) => new((nint)range.Location, (nint)range.Length);

    /// <summary>Handles <c>setAccessibilitySelectedTextRange:</c>.</summary>
    /// <param name="range">The range to select.</param>
    private void SetSelectedRange(NSRange range)
    {
        if (Resolve(out var store, out var slot) && _bridge.Tree.Requests is { } requests)
        {
            _ = MacAccessibilityText.SetSelectedRange(store, requests, slot, range.Location, range.Length);
        }
    }
}
