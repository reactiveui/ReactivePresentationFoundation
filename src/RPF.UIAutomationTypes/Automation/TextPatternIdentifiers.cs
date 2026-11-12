// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the text control pattern.</summary>
public static class TextPatternIdentifiers
{
    /// <summary>The value returned when a text attribute varies across a range.</summary>
    public static readonly object MixedAttributeValue = new();

    /// <summary>Identifies the text changed event.</summary>
    public static readonly AutomationEvent TextChangedEvent = new(20_015, "TextPatternIdentifiers.TextChangedEvent");

    /// <summary>Identifies the text selection changed event.</summary>
    public static readonly AutomationEvent TextSelectionChangedEvent = new(20_014, "TextPatternIdentifiers.TextSelectionChangedEvent");

    /// <summary>Identifies the text control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_014, "TextPatternIdentifiers.Pattern");

    /// <summary>Identifies the animation style text attribute.</summary>
    public static readonly AutomationTextAttribute AnimationStyleAttribute = new(40_000, "TextPatternIdentifiers.AnimationStyleAttribute");

    /// <summary>Identifies the background color text attribute.</summary>
    public static readonly AutomationTextAttribute BackgroundColorAttribute = new(40_001, "TextPatternIdentifiers.BackgroundColorAttribute");

    /// <summary>Identifies the bullet style text attribute.</summary>
    public static readonly AutomationTextAttribute BulletStyleAttribute = new(40_002, "TextPatternIdentifiers.BulletStyleAttribute");

    /// <summary>Identifies the cap style text attribute.</summary>
    public static readonly AutomationTextAttribute CapStyleAttribute = new(40_003, "TextPatternIdentifiers.CapStyleAttribute");

    /// <summary>Identifies the culture text attribute.</summary>
    public static readonly AutomationTextAttribute CultureAttribute = new(40_004, "TextPatternIdentifiers.CultureAttribute");

    /// <summary>Identifies the font name text attribute.</summary>
    public static readonly AutomationTextAttribute FontNameAttribute = new(40_005, "TextPatternIdentifiers.FontNameAttribute");

    /// <summary>Identifies the font size text attribute.</summary>
    public static readonly AutomationTextAttribute FontSizeAttribute = new(40_006, "TextPatternIdentifiers.FontSizeAttribute");

    /// <summary>Identifies the font weight text attribute.</summary>
    public static readonly AutomationTextAttribute FontWeightAttribute = new(40_007, "TextPatternIdentifiers.FontWeightAttribute");

    /// <summary>Identifies the foreground color text attribute.</summary>
    public static readonly AutomationTextAttribute ForegroundColorAttribute = new(40_008, "TextPatternIdentifiers.ForegroundColorAttribute");

    /// <summary>Identifies the horizontal text alignment text attribute.</summary>
    public static readonly AutomationTextAttribute HorizontalTextAlignmentAttribute = new(40_009, "TextPatternIdentifiers.HorizontalTextAlignmentAttribute");

    /// <summary>Identifies the indentation first line text attribute.</summary>
    public static readonly AutomationTextAttribute IndentationFirstLineAttribute = new(40_010, "TextPatternIdentifiers.IndentationFirstLineAttribute");

    /// <summary>Identifies the indentation leading text attribute.</summary>
    public static readonly AutomationTextAttribute IndentationLeadingAttribute = new(40_011, "TextPatternIdentifiers.IndentationLeadingAttribute");

    /// <summary>Identifies the indentation trailing text attribute.</summary>
    public static readonly AutomationTextAttribute IndentationTrailingAttribute = new(40_012, "TextPatternIdentifiers.IndentationTrailingAttribute");

    /// <summary>Identifies the is hidden text attribute.</summary>
    public static readonly AutomationTextAttribute IsHiddenAttribute = new(40_013, "TextPatternIdentifiers.IsHiddenAttribute");

    /// <summary>Identifies the is italic text attribute.</summary>
    public static readonly AutomationTextAttribute IsItalicAttribute = new(40_014, "TextPatternIdentifiers.IsItalicAttribute");

    /// <summary>Identifies the is read only text attribute.</summary>
    public static readonly AutomationTextAttribute IsReadOnlyAttribute = new(40_015, "TextPatternIdentifiers.IsReadOnlyAttribute");

    /// <summary>Identifies the is subscript text attribute.</summary>
    public static readonly AutomationTextAttribute IsSubscriptAttribute = new(40_016, "TextPatternIdentifiers.IsSubscriptAttribute");

    /// <summary>Identifies the is superscript text attribute.</summary>
    public static readonly AutomationTextAttribute IsSuperscriptAttribute = new(40_017, "TextPatternIdentifiers.IsSuperscriptAttribute");

    /// <summary>Identifies the margin bottom text attribute.</summary>
    public static readonly AutomationTextAttribute MarginBottomAttribute = new(40_018, "TextPatternIdentifiers.MarginBottomAttribute");

    /// <summary>Identifies the margin leading text attribute.</summary>
    public static readonly AutomationTextAttribute MarginLeadingAttribute = new(40_019, "TextPatternIdentifiers.MarginLeadingAttribute");

    /// <summary>Identifies the margin top text attribute.</summary>
    public static readonly AutomationTextAttribute MarginTopAttribute = new(40_020, "TextPatternIdentifiers.MarginTopAttribute");

    /// <summary>Identifies the margin trailing text attribute.</summary>
    public static readonly AutomationTextAttribute MarginTrailingAttribute = new(40_021, "TextPatternIdentifiers.MarginTrailingAttribute");

    /// <summary>Identifies the outline styles text attribute.</summary>
    public static readonly AutomationTextAttribute OutlineStylesAttribute = new(40_022, "TextPatternIdentifiers.OutlineStylesAttribute");

    /// <summary>Identifies the overline color text attribute.</summary>
    public static readonly AutomationTextAttribute OverlineColorAttribute = new(40_023, "TextPatternIdentifiers.OverlineColorAttribute");

    /// <summary>Identifies the overline style text attribute.</summary>
    public static readonly AutomationTextAttribute OverlineStyleAttribute = new(40_024, "TextPatternIdentifiers.OverlineStyleAttribute");

    /// <summary>Identifies the strikethrough color text attribute.</summary>
    public static readonly AutomationTextAttribute StrikethroughColorAttribute = new(40_025, "TextPatternIdentifiers.StrikethroughColorAttribute");

    /// <summary>Identifies the strikethrough style text attribute.</summary>
    public static readonly AutomationTextAttribute StrikethroughStyleAttribute = new(40_026, "TextPatternIdentifiers.StrikethroughStyleAttribute");

    /// <summary>Identifies the tabs text attribute.</summary>
    public static readonly AutomationTextAttribute TabsAttribute = new(40_027, "TextPatternIdentifiers.TabsAttribute");

    /// <summary>Identifies the text flow directions text attribute.</summary>
    public static readonly AutomationTextAttribute TextFlowDirectionsAttribute = new(40_028, "TextPatternIdentifiers.TextFlowDirectionsAttribute");

    /// <summary>Identifies the underline color text attribute.</summary>
    public static readonly AutomationTextAttribute UnderlineColorAttribute = new(40_029, "TextPatternIdentifiers.UnderlineColorAttribute");

    /// <summary>Identifies the underline style text attribute.</summary>
    public static readonly AutomationTextAttribute UnderlineStyleAttribute = new(40_030, "TextPatternIdentifiers.UnderlineStyleAttribute");
}
