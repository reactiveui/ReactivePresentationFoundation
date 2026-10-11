// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows.Tests;

/// <summary>A managed text provider with a document range and a selection, which records the calls that reach it.</summary>
internal sealed class FakeUiaTextProvider : ITextProvider
{
    /// <summary>Initializes a new instance of the <see cref="FakeUiaTextProvider"/> class.</summary>
    internal FakeUiaTextProvider()
    {
        Document = new("document", Log);
        Selection = [new("selection", Log)];
    }

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => Document;

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => SupportedTextSelection.Multiple;

    /// <summary>Gets the log of the calls.</summary>
    internal List<string> Log { get; } = [];

    /// <summary>Gets the document range.</summary>
    internal FakeUiaText Document { get; }

    /// <summary>Gets the selected ranges.</summary>
    internal List<FakeUiaText> Selection { get; }

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() => [.. Selection];

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() => [new FakeUiaText("visible", Log), new FakeUiaText("also visible", Log)];

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement)
    {
        Log.Add($"from child {childElement is not null}");
        return new FakeUiaText("child", Log);
    }

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point screenLocation)
    {
        Log.Add($"from point {screenLocation.X} {screenLocation.Y}");
        return new FakeUiaText("point", Log);
    }
}
