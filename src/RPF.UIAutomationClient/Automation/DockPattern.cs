// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the dock pattern.</summary>
public class DockPattern : BasePattern
{
    /// <summary>The dock position property value.</summary>
    public static readonly AutomationProperty DockPositionProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Gets the cached.</summary>
    public DockPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public DockPatternInformation Current { get; }

    /// <summary>Sets the dock position.</summary>
    /// <param name="dockPosition">The dock position.</param>
    public void SetDockPosition(DockPosition dockPosition) => throw new NotSupportedException("DockPattern.SetDockPosition is not implemented by RPF yet.");

    /// <summary>Represents the dock pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct DockPatternInformation
    {
        /// <summary>Gets the dock position.</summary>
        public DockPosition DockPosition { get; }
    }
}
