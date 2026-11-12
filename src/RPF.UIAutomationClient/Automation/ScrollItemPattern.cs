// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the scroll item pattern.</summary>
public class ScrollItemPattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Performs the scroll into view operation.</summary>
    public void ScrollIntoView() => throw new NotSupportedException("ScrollItemPattern.ScrollIntoView is not implemented by RPF yet.");
}
