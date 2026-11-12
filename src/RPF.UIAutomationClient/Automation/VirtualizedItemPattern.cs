// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the virtualized item pattern.</summary>
public class VirtualizedItemPattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Performs the realize operation.</summary>
    public void Realize() => throw new NotSupportedException("VirtualizedItemPattern.Realize is not implemented by RPF yet.");
}
