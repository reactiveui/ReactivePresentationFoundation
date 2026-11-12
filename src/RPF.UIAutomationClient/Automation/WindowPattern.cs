// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the window pattern.</summary>
public class WindowPattern : BasePattern
{
    /// <summary>The can maximize property value.</summary>
    public static readonly AutomationProperty CanMaximizeProperty;

    /// <summary>The can minimize property value.</summary>
    public static readonly AutomationProperty CanMinimizeProperty;

    /// <summary>The is modal property value.</summary>
    public static readonly AutomationProperty IsModalProperty;

    /// <summary>The is topmost property value.</summary>
    public static readonly AutomationProperty IsTopmostProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>The window closed event value.</summary>
    public static readonly AutomationEvent WindowClosedEvent;

    /// <summary>The window interaction state property value.</summary>
    public static readonly AutomationProperty WindowInteractionStateProperty;

    /// <summary>The window opened event value.</summary>
    public static readonly AutomationEvent WindowOpenedEvent;

    /// <summary>The window visual state property value.</summary>
    public static readonly AutomationProperty WindowVisualStateProperty;

    /// <summary>Gets the cached.</summary>
    public WindowPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public WindowPatternInformation Current { get; }

    /// <summary>Performs the close operation.</summary>
    public void Close() => throw new NotSupportedException("WindowPattern.Close is not implemented by RPF yet.");

    /// <summary>Sets the window visual state.</summary>
    /// <param name="state">The state.</param>
    public void SetWindowVisualState(WindowVisualState state) => throw new NotSupportedException("WindowPattern.SetWindowVisualState is not implemented by RPF yet.");

    /// <summary>Performs the wait for input idle operation.</summary>
    /// <param name="milliseconds">The milliseconds.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public bool WaitForInputIdle(int milliseconds) => throw new NotSupportedException("WindowPattern.WaitForInputIdle is not implemented by RPF yet.");

    /// <summary>Represents the window pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct WindowPatternInformation
    {
        /// <summary>Gets a value indicating whether can maximize applies.</summary>
        public bool CanMaximize { get; }

        /// <summary>Gets a value indicating whether can minimize applies.</summary>
        public bool CanMinimize { get; }

        /// <summary>Gets a value indicating whether is modal applies.</summary>
        public bool IsModal { get; }

        /// <summary>Gets a value indicating whether is topmost applies.</summary>
        public bool IsTopmost { get; }

        /// <summary>Gets the window interaction state.</summary>
        public WindowInteractionState WindowInteractionState { get; }

        /// <summary>Gets the window visual state.</summary>
        public WindowVisualState WindowVisualState { get; }
    }
}
