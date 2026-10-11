// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Tracks pending pointer movement until GTK has observed it.</summary>
    /// <param name="window">The chooser.</param>
    /// <param name="targetX">The target X position.</param>
    /// <param name="targetY">The target Y position.</param>
    private sealed class NestedPointerState(nint window, int targetX, int targetY)
    {
        /// <summary>Gets the chooser.</summary>
        internal nint Window { get; } = window;

        /// <summary>Gets the target X position.</summary>
        internal int TargetX { get; } = targetX;

        /// <summary>Gets the target Y position.</summary>
        internal int TargetY { get; } = targetY;

        /// <summary>Gets or sets the last host X coordinate.</summary>
        internal int X { get; set; }

        /// <summary>Gets or sets the last host Y coordinate.</summary>
        internal int Y { get; set; }

        /// <summary>Gets or sets the next search cell.</summary>
        internal int GridIndex { get; set; }

        /// <summary>Gets or sets the number of pointer correction attempts.</summary>
        internal int Corrections { get; set; }

        /// <summary>Gets or sets whether a motion was submitted.</summary>
        internal bool HasMove { get; set; }
    }
}
