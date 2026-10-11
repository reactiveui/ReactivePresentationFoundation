// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;
using RPF.UiaCore;

namespace RPF.Platform.Windows;

/// <summary>A managed text provider over a native <c>ITextProvider2</c>: the members of <see cref="ITextProvider"/>, the caret and the ranges of annotations.</summary>
/// <remarks>
/// WPF has no managed <c>ITextProvider2</c>; the caret and annotation members are the additive RPF interfaces <see cref="ITextCaretProvider"/>
/// and <see cref="ITextAnnotationProvider"/>.
/// </remarks>
/// <param name="text">The text provider over the <c>ITextProvider2</c> pointer.</param>
internal sealed class UiaNativeText2(UiaNativeText text) : ITextProvider, ITextCaretProvider, ITextAnnotationProvider
{
    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => text.DocumentRange;

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => text.SupportedTextSelection;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() => text.GetSelection();

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() => text.GetVisibleRanges();

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) => text.RangeFromChild(childElement);

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point screenLocation) => text.RangeFromPoint(screenLocation);

    /// <inheritdoc/>
    public ITextRangeProvider? GetCaretRange(out bool isActive) => text.GetCaretRange(out isActive);

    /// <inheritdoc/>
    public ITextRangeProvider? RangeFromAnnotation(IRawElementProviderSimple annotation) => text.RangeFromAnnotation(annotation);
}
