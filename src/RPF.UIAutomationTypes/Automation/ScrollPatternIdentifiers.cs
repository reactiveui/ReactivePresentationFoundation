// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the identifiers of the scroll control pattern.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2311", Justification = "WPF declares NoScroll as a public constant.")]
public static class ScrollPatternIdentifiers
{
    /// <summary>The scroll percentage reported when scrolling is not possible in a direction.</summary>
    public const double NoScroll = -1;

    /// <summary>Identifies the scroll control pattern.</summary>
    public static readonly AutomationPattern Pattern = new(10_004, "ScrollPatternIdentifiers.Pattern");

    /// <summary>Identifies the horizontal scroll percent property.</summary>
    public static readonly AutomationProperty HorizontalScrollPercentProperty = new(30_053, "ScrollPatternIdentifiers.HorizontalScrollPercentProperty");

    /// <summary>Identifies the horizontal view size property.</summary>
    public static readonly AutomationProperty HorizontalViewSizeProperty = new(30_054, "ScrollPatternIdentifiers.HorizontalViewSizeProperty");

    /// <summary>Identifies the horizontally scrollable property.</summary>
    public static readonly AutomationProperty HorizontallyScrollableProperty = new(30_057, "ScrollPatternIdentifiers.HorizontallyScrollableProperty");

    /// <summary>Identifies the vertical scroll percent property.</summary>
    public static readonly AutomationProperty VerticalScrollPercentProperty = new(30_055, "ScrollPatternIdentifiers.VerticalScrollPercentProperty");

    /// <summary>Identifies the vertical view size property.</summary>
    public static readonly AutomationProperty VerticalViewSizeProperty = new(30_056, "ScrollPatternIdentifiers.VerticalViewSizeProperty");

    /// <summary>Identifies the vertically scrollable property.</summary>
    public static readonly AutomationProperty VerticallyScrollableProperty = new(30_058, "ScrollPatternIdentifiers.VerticallyScrollableProperty");
}
