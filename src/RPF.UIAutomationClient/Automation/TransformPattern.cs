// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the transform pattern.</summary>
public class TransformPattern : BasePattern
{
    /// <summary>The can move property value.</summary>
    public static readonly AutomationProperty CanMoveProperty;

    /// <summary>The can resize property value.</summary>
    public static readonly AutomationProperty CanResizeProperty;

    /// <summary>The can rotate property value.</summary>
    public static readonly AutomationProperty CanRotateProperty;

    /// <summary>The pattern value.</summary>
    public static readonly AutomationPattern Pattern;

    /// <summary>Gets the cached.</summary>
    public TransformPatternInformation Cached { get; }

    /// <summary>Gets the current.</summary>
    public TransformPatternInformation Current { get; }

    /// <summary>Performs the move operation.</summary>
    /// <param name="x">The x.</param>
    /// <param name="y">The y.</param>
    public void Move(double x, double y) => throw new NotSupportedException("TransformPattern.Move is not implemented by RPF yet.");

    /// <summary>Performs the resize operation.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Resize(double width, double height) => throw new NotSupportedException("TransformPattern.Resize is not implemented by RPF yet.");

    /// <summary>Performs the rotate operation.</summary>
    /// <param name="degrees">The degrees.</param>
    public void Rotate(double degrees) => throw new NotSupportedException("TransformPattern.Rotate is not implemented by RPF yet.");

    /// <summary>Represents the transform pattern information.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "WPF declares this structure without equality members.")]
    public readonly struct TransformPatternInformation
    {
        /// <summary>Gets a value indicating whether can move applies.</summary>
        public bool CanMove { get; }

        /// <summary>Gets a value indicating whether can resize applies.</summary>
        public bool CanResize { get; }

        /// <summary>Gets a value indicating whether can rotate applies.</summary>
        public bool CanRotate { get; }
    }
}
