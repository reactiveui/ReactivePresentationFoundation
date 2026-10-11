// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/TextPattern.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the text pattern.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class TextPattern : BasePattern
{
    /// <summary>The animation style attribute value.</summary>
    public static readonly AutomationTextAttribute AnimationStyleAttribute = TextPatternIdentifiers.AnimationStyleAttribute;

    /// <summary>The background color attribute value.</summary>
    public static readonly AutomationTextAttribute BackgroundColorAttribute = TextPatternIdentifiers.BackgroundColorAttribute;

    /// <summary>The bullet style attribute value.</summary>
    public static readonly AutomationTextAttribute BulletStyleAttribute = TextPatternIdentifiers.BulletStyleAttribute;

    /// <summary>The cap style attribute value.</summary>
    public static readonly AutomationTextAttribute CapStyleAttribute = TextPatternIdentifiers.CapStyleAttribute;

    /// <summary>The culture attribute value.</summary>
    public static readonly AutomationTextAttribute CultureAttribute = TextPatternIdentifiers.CultureAttribute;

    /// <summary>The font name attribute value.</summary>
    public static readonly AutomationTextAttribute FontNameAttribute = TextPatternIdentifiers.FontNameAttribute;

    /// <summary>The font size attribute value.</summary>
    public static readonly AutomationTextAttribute FontSizeAttribute = TextPatternIdentifiers.FontSizeAttribute;

    /// <summary>The font weight attribute value.</summary>
    public static readonly AutomationTextAttribute FontWeightAttribute = TextPatternIdentifiers.FontWeightAttribute;

    /// <summary>The foreground color attribute value.</summary>
    public static readonly AutomationTextAttribute ForegroundColorAttribute = TextPatternIdentifiers.ForegroundColorAttribute;

    /// <summary>The horizontal text alignment attribute value.</summary>
    public static readonly AutomationTextAttribute HorizontalTextAlignmentAttribute = TextPatternIdentifiers.HorizontalTextAlignmentAttribute;

    /// <summary>The indentation first line attribute value.</summary>
    public static readonly AutomationTextAttribute IndentationFirstLineAttribute = TextPatternIdentifiers.IndentationFirstLineAttribute;

    /// <summary>The indentation leading attribute value.</summary>
    public static readonly AutomationTextAttribute IndentationLeadingAttribute = TextPatternIdentifiers.IndentationLeadingAttribute;

    /// <summary>The indentation trailing attribute value.</summary>
    public static readonly AutomationTextAttribute IndentationTrailingAttribute = TextPatternIdentifiers.IndentationTrailingAttribute;

    /// <summary>The is hidden attribute value.</summary>
    public static readonly AutomationTextAttribute IsHiddenAttribute = TextPatternIdentifiers.IsHiddenAttribute;

    /// <summary>The is italic attribute value.</summary>
    public static readonly AutomationTextAttribute IsItalicAttribute = TextPatternIdentifiers.IsItalicAttribute;

    /// <summary>The is read only attribute value.</summary>
    public static readonly AutomationTextAttribute IsReadOnlyAttribute = TextPatternIdentifiers.IsReadOnlyAttribute;

    /// <summary>The is subscript attribute value.</summary>
    public static readonly AutomationTextAttribute IsSubscriptAttribute = TextPatternIdentifiers.IsSubscriptAttribute;

    /// <summary>The is superscript attribute value.</summary>
    public static readonly AutomationTextAttribute IsSuperscriptAttribute = TextPatternIdentifiers.IsSuperscriptAttribute;

    /// <summary>The margin bottom attribute value.</summary>
    public static readonly AutomationTextAttribute MarginBottomAttribute = TextPatternIdentifiers.MarginBottomAttribute;

    /// <summary>The margin leading attribute value.</summary>
    public static readonly AutomationTextAttribute MarginLeadingAttribute = TextPatternIdentifiers.MarginLeadingAttribute;

    /// <summary>The margin top attribute value.</summary>
    public static readonly AutomationTextAttribute MarginTopAttribute = TextPatternIdentifiers.MarginTopAttribute;

    /// <summary>The margin trailing attribute value.</summary>
    public static readonly AutomationTextAttribute MarginTrailingAttribute = TextPatternIdentifiers.MarginTrailingAttribute;

    /// <summary>The mixed attribute value.</summary>
    public static readonly object MixedAttributeValue = TextPatternIdentifiers.MixedAttributeValue;

    /// <summary>The outline styles attribute value.</summary>
    public static readonly AutomationTextAttribute OutlineStylesAttribute = TextPatternIdentifiers.OutlineStylesAttribute;

    /// <summary>The overline color attribute value.</summary>
    public static readonly AutomationTextAttribute OverlineColorAttribute = TextPatternIdentifiers.OverlineColorAttribute;

    /// <summary>The overline style attribute value.</summary>
    public static readonly AutomationTextAttribute OverlineStyleAttribute = TextPatternIdentifiers.OverlineStyleAttribute;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern = TextPatternIdentifiers.Pattern;

    /// <summary>The strikethrough color attribute value.</summary>
    public static readonly AutomationTextAttribute StrikethroughColorAttribute = TextPatternIdentifiers.StrikethroughColorAttribute;

    /// <summary>The strikethrough style attribute value.</summary>
    public static readonly AutomationTextAttribute StrikethroughStyleAttribute = TextPatternIdentifiers.StrikethroughStyleAttribute;

    /// <summary>The tabs attribute value.</summary>
    public static readonly AutomationTextAttribute TabsAttribute = TextPatternIdentifiers.TabsAttribute;

    /// <summary>The text changed event value.</summary>
    public static readonly AutomationEvent TextChangedEvent = TextPatternIdentifiers.TextChangedEvent;

    /// <summary>The text flow directions attribute value.</summary>
    public static readonly AutomationTextAttribute TextFlowDirectionsAttribute = TextPatternIdentifiers.TextFlowDirectionsAttribute;

    /// <summary>The text selection changed event value.</summary>
    public static readonly AutomationEvent TextSelectionChangedEvent = TextPatternIdentifiers.TextSelectionChangedEvent;

    /// <summary>The underline color attribute value.</summary>
    public static readonly AutomationTextAttribute UnderlineColorAttribute = TextPatternIdentifiers.UnderlineColorAttribute;

    /// <summary>The underline style attribute value.</summary>
    public static readonly AutomationTextAttribute UnderlineStyleAttribute = TextPatternIdentifiers.UnderlineStyleAttribute;

    /// <summary>The provider that does the work.</summary>
    private readonly ITextProvider _provider;

    /// <summary>Initializes a new instance of the <see cref="TextPattern"/> class.</summary>
    /// <param name="element">The element.</param>
    /// <param name="provider">The provider.</param>
    /// <param name="cached">Whether the pattern reads from the cache.</param>
    internal TextPattern(AutomationElement element, ITextProvider provider, bool cached)
        : base(element, cached) => _provider = provider;

    /// <summary>Gets the range that covers the whole text of the element.</summary>
    public TextPatternRange DocumentRange
    {
        get
        {
            RequireCurrent();
            return new(this, _provider.DocumentRange);
        }
    }

    /// <summary>Gets whether the element supports no selection, one selection or several.</summary>
    public SupportedTextSelection SupportedTextSelection
    {
        get
        {
            RequireCurrent();
            return _provider.SupportedTextSelection;
        }
    }

    /// <summary>Gets the ranges that are selected.</summary>
    /// <returns>The ranges.</returns>
    public TextPatternRange[] GetSelection()
    {
        RequireCurrent();
        return Wrap(_provider.GetSelection());
    }

    /// <summary>Gets the ranges that are visible.</summary>
    /// <returns>The ranges.</returns>
    public TextPatternRange[] GetVisibleRanges()
    {
        RequireCurrent();
        return Wrap(_provider.GetVisibleRanges());
    }

    /// <summary>Gets the range that covers a child element embedded in the text.</summary>
    /// <param name="childElement">The child.</param>
    /// <returns>The range.</returns>
    public TextPatternRange RangeFromChild(AutomationElement childElement)
    {
        ArgumentNullException.ThrowIfNull(childElement);
        RequireCurrent();
        return new(this, _provider.RangeFromChild(childElement.Provider));
    }

    /// <summary>Gets the range at a point of the screen.</summary>
    /// <param name="screenLocation">The point.</param>
    /// <returns>The range.</returns>
    public TextPatternRange RangeFromPoint(Point screenLocation)
    {
        RequireCurrent();
        return new(this, _provider.RangeFromPoint(screenLocation));
    }

    /// <summary>Wraps the ranges of a provider.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <returns>The wrapped ranges, or none.</returns>
    private TextPatternRange[] Wrap(ITextRangeProvider[] ranges)
    {
        if (ranges is null)
        {
            return [];
        }

        var wrapped = new TextPatternRange[ranges.Length];
        for (var index = 0; index < ranges.Length; index++)
        {
            wrapped[index] = new(this, ranges[index]);
        }

        return wrapped;
    }
}
