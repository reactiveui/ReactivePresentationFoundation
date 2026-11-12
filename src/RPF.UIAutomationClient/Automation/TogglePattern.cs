// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the toggle pattern.</summary>
public class TogglePattern : BasePattern
{
    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The toggle state property value.</summary>
    public static readonly AutomationProperty ToggleStateProperty;

    /// <summary>Gets the cached.</summary>
    public TogglePatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public TogglePatternInformation Current { get; }

    /// <summary>Performs the toggle operation.</summary>
    public void Toggle() => throw new NotSupportedException("TogglePattern.Toggle is not implemented by RPF yet.");

    /// <summary>Represents the toggle pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TogglePatternInformation
    {
        /// <summary>Gets the toggle state.</summary>
        public ToggleState ToggleState { get; }
    }
}
