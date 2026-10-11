// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.UIAutomationClient.Tests;

/// <summary>An element that supports the text pattern over a fixed string; no control of RPF provides a text pattern yet.</summary>
internal sealed class FakeTextProvider : IRawElementProviderSimple, ITextProvider
{
    /// <summary>The text of the element.</summary>
    internal const string Content = "Hello wonderful world";

    /// <summary>The number the culture attribute returns: the locale identifier of the United States.</summary>
    internal const int UsLocale = 1033;

    /// <summary>The name of the element.</summary>
    internal const string ElementName = "Document";

    /// <summary>The selected range.</summary>
    private FakeTextRange _selection = new(0, 0);

    /// <inheritdoc/>
    public ProviderOptions ProviderOptions => ProviderOptions.ServerSideProvider;

    /// <inheritdoc/>
    public IRawElementProviderSimple HostRawElementProvider => null!;

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => new FakeTextRange(this, 0, Content.Length);

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection => SupportedTextSelection.Single;

    /// <inheritdoc/>
    public object GetPatternProvider(int patternId) => patternId == TextPatternIdentifiers.Pattern.Id ? this : null!;

    /// <inheritdoc/>
    public object GetPropertyValue(int propertyId) => propertyId == AutomationElementIdentifiers.NameProperty.Id ? ElementName : null!;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() => [new FakeTextRange(this, _selection.Start, _selection.End)];

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() => [DocumentRange];

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement) => new FakeTextRange(this, 0, 0);

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point screenLocation) => new FakeTextRange(this, (int)screenLocation.X, (int)screenLocation.X);

    /// <summary>Records the range the client selected.</summary>
    /// <param name="range">The range.</param>
    internal void Select(FakeTextRange range) => _selection = range;
}
