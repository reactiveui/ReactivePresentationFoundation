// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Ink;

namespace System.Windows.Controls;

/// <summary>Provides data for the InkCanvas stroke-collected event.</summary>
public class InkCanvasStrokeCollectedEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="InkCanvasStrokeCollectedEventArgs"/> class.</summary>
    /// <param name="stroke">The collected stroke.</param>
    public InkCanvasStrokeCollectedEventArgs(Stroke stroke)
        : base(InkCanvas.StrokeCollectedEvent)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        Stroke = stroke;
    }

    /// <summary>Gets the stroke that was collected.</summary>
    public Stroke Stroke { get; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) =>
        ((InkCanvasStrokeCollectedEventHandler)genericHandler)(genericTarget, this);
}
