// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.UiaCore;

namespace RPF.Platform.Windows.Tests;

/// <summary>A managed text provider that reports its own caret and annotations, over a plain fake text provider.</summary>
internal sealed class FakeUiaCaretText : ITextProvider, ITextCaretProvider, ITextAnnotationProvider
{
    /// <summary>The text provider that answers the members of <see cref="ITextProvider"/>.</summary>
    private readonly FakeUiaTextProvider _inner = new();

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => _inner.DocumentRange;

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => _inner.SupportedTextSelection;

    /// <summary>Gets the log of the calls.</summary>
    internal List<string> Log => _inner.Log;

    /// <summary>Gets the ranges that the selection hands out.</summary>
    internal List<FakeUiaText> Selection => _inner.Selection;

    /// <summary>Gets or sets the range that is the caret, or null for no caret.</summary>
    internal ITextRangeProvider? Caret { get; set; }

    /// <summary>Gets or sets a value indicating whether the caret is active.</summary>
    internal bool Active { get; set; }

    /// <summary>Gets or sets the range that every annotation covers.</summary>
    internal ITextRangeProvider? Annotated { get; set; }

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() => _inner.GetSelection();

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() => _inner.GetVisibleRanges();

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) => _inner.RangeFromChild(childElement);

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point screenLocation) => _inner.RangeFromPoint(screenLocation);

    /// <inheritdoc/>
    public ITextRangeProvider? GetCaretRange(out bool isActive)
    {
        Log.Add("caret");
        isActive = Active;
        return Caret;
    }

    /// <inheritdoc/>
    public ITextRangeProvider? RangeFromAnnotation(IRawElementProviderSimple annotation)
    {
        Log.Add($"annotation {annotation is not null}");
        return Annotated;
    }
}
