// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the expand collapse pattern.</summary>
public class ExpandCollapsePattern : BasePattern
{
    /// <summary>The expand collapse state property value.</summary>
    public static readonly AutomationProperty ExpandCollapseStateProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Gets the cached.</summary>
    public ExpandCollapsePatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public ExpandCollapsePatternInformation Current { get; }

    /// <summary>Performs the collapse operation.</summary>
    public void Collapse() => throw new NotSupportedException("ExpandCollapsePattern.Collapse is not implemented by RPF yet.");

    /// <summary>Performs the expand operation.</summary>
    public void Expand() => throw new NotSupportedException("ExpandCollapsePattern.Expand is not implemented by RPF yet.");

    /// <summary>Represents the expand collapse pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct ExpandCollapsePatternInformation
    {
        /// <summary>Gets the expand collapse state.</summary>
        public ExpandCollapseState ExpandCollapseState { get; }
    }
}
