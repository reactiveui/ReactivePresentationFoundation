// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Ink;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides data for an ink canvas stroke erasing event.</summary>
public class InkCanvasStrokeErasingEventArgs : CancelEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="InkCanvasStrokeErasingEventArgs"/> class.</summary>
    /// <param name="stroke">The stroke being erased.</param>
    internal InkCanvasStrokeErasingEventArgs(Stroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        Stroke = stroke;
    }

    /// <summary>Gets the stroke being erased.</summary>
    public Stroke Stroke { get; }
}

#nullable restore annotations
