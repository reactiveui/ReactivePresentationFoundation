// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Text;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the text pattern.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class TextPattern : BasePattern
{
    /// <summary>The animation style attribute value.</summary>
    public static readonly AutomationTextAttribute AnimationStyleAttribute;

    /// <summary>The background color attribute value.</summary>
    public static readonly AutomationTextAttribute BackgroundColorAttribute;

    /// <summary>The bullet style attribute value.</summary>
    public static readonly AutomationTextAttribute BulletStyleAttribute;

    /// <summary>The cap style attribute value.</summary>
    public static readonly AutomationTextAttribute CapStyleAttribute;

    /// <summary>The culture attribute value.</summary>
    public static readonly AutomationTextAttribute CultureAttribute;

    /// <summary>The font name attribute value.</summary>
    public static readonly AutomationTextAttribute FontNameAttribute;

    /// <summary>The font size attribute value.</summary>
    public static readonly AutomationTextAttribute FontSizeAttribute;

    /// <summary>The font weight attribute value.</summary>
    public static readonly AutomationTextAttribute FontWeightAttribute;

    /// <summary>The foreground color attribute value.</summary>
    public static readonly AutomationTextAttribute ForegroundColorAttribute;

    /// <summary>The horizontal text alignment attribute value.</summary>
    public static readonly AutomationTextAttribute HorizontalTextAlignmentAttribute;

    /// <summary>The indentation first line attribute value.</summary>
    public static readonly AutomationTextAttribute IndentationFirstLineAttribute;

    /// <summary>The indentation leading attribute value.</summary>
    public static readonly AutomationTextAttribute IndentationLeadingAttribute;

    /// <summary>The indentation trailing attribute value.</summary>
    public static readonly AutomationTextAttribute IndentationTrailingAttribute;

    /// <summary>The is hidden attribute value.</summary>
    public static readonly AutomationTextAttribute IsHiddenAttribute;

    /// <summary>The is italic attribute value.</summary>
    public static readonly AutomationTextAttribute IsItalicAttribute;

    /// <summary>The is read only attribute value.</summary>
    public static readonly AutomationTextAttribute IsReadOnlyAttribute;

    /// <summary>The is subscript attribute value.</summary>
    public static readonly AutomationTextAttribute IsSubscriptAttribute;

    /// <summary>The is superscript attribute value.</summary>
    public static readonly AutomationTextAttribute IsSuperscriptAttribute;

    /// <summary>The margin bottom attribute value.</summary>
    public static readonly AutomationTextAttribute MarginBottomAttribute;

    /// <summary>The margin leading attribute value.</summary>
    public static readonly AutomationTextAttribute MarginLeadingAttribute;

    /// <summary>The margin top attribute value.</summary>
    public static readonly AutomationTextAttribute MarginTopAttribute;

    /// <summary>The margin trailing attribute value.</summary>
    public static readonly AutomationTextAttribute MarginTrailingAttribute;

    /// <summary>The mixed attribute value.</summary>
    public static readonly object MixedAttributeValue = new();

    /// <summary>The outline styles attribute value.</summary>
    public static readonly AutomationTextAttribute OutlineStylesAttribute;

    /// <summary>The overline color attribute value.</summary>
    public static readonly AutomationTextAttribute OverlineColorAttribute;

    /// <summary>The overline style attribute value.</summary>
    public static readonly AutomationTextAttribute OverlineStyleAttribute;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The strikethrough color attribute value.</summary>
    public static readonly AutomationTextAttribute StrikethroughColorAttribute;

    /// <summary>The strikethrough style attribute value.</summary>
    public static readonly AutomationTextAttribute StrikethroughStyleAttribute;

    /// <summary>The tabs attribute value.</summary>
    public static readonly AutomationTextAttribute TabsAttribute;

    /// <summary>The text changed event value.</summary>
    public static readonly AutomationEvent TextChangedEvent;

    /// <summary>The text flow directions attribute value.</summary>
    public static readonly AutomationTextAttribute TextFlowDirectionsAttribute;

    /// <summary>The text selection changed event value.</summary>
    public static readonly AutomationEvent TextSelectionChangedEvent;

    /// <summary>The underline color attribute value.</summary>
    public static readonly AutomationTextAttribute UnderlineColorAttribute;

    /// <summary>The underline style attribute value.</summary>
    public static readonly AutomationTextAttribute UnderlineStyleAttribute;

    /// <summary>Gets the document range.</summary>
    public TextPatternRange DocumentRange { get; }

    /// <summary>Gets the supported text selection.</summary>
    public SupportedTextSelection SupportedTextSelection { get; }

    /// <summary>Gets the selection.</summary>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange[] GetSelection() => throw new NotSupportedException("TextPattern.GetSelection is not implemented by RPF yet.");

    /// <summary>Gets the visible ranges.</summary>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange[] GetVisibleRanges() => throw new NotSupportedException("TextPattern.GetVisibleRanges is not implemented by RPF yet.");

    /// <summary>Performs the range from child operation.</summary>
    /// <param name="childElement">The child element.</param>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange RangeFromChild(AutomationElement childElement) => throw new NotSupportedException("TextPattern.RangeFromChild is not implemented by RPF yet.");

    /// <summary>Performs the range from point operation.</summary>
    /// <param name="screenLocation">The screen location.</param>
    /// <returns>The text pattern range.</returns>
    public TextPatternRange RangeFromPoint(Point screenLocation) => throw new NotSupportedException("TextPattern.RangeFromPoint is not implemented by RPF yet.");
}
