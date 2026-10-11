// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Provides data for a change that replaces the drawing attributes of a stroke collection or stroke.</summary>
public class DrawingAttributesReplacedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DrawingAttributesReplacedEventArgs"/> class.</summary>
    /// <param name="newDrawingAttributes">The drawing attributes that replaced the previous ones.</param>
    /// <param name="previousDrawingAttributes">The drawing attributes that were replaced.</param>
    public DrawingAttributesReplacedEventArgs(DrawingAttributes newDrawingAttributes, DrawingAttributes previousDrawingAttributes)
    {
        NewDrawingAttributes = newDrawingAttributes;
        PreviousDrawingAttributes = previousDrawingAttributes;
    }

    /// <summary>Gets the drawing attributes that replaced the previous ones.</summary>
    public DrawingAttributes NewDrawingAttributes { get; }

    /// <summary>Gets the drawing attributes that were replaced.</summary>
    public DrawingAttributes PreviousDrawingAttributes { get; }
}

/// <summary>Represents the method that handles a change of drawing attributes.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF DrawingAttributesReplacedEventHandler delegate name.")]
public delegate void DrawingAttributesReplacedEventHandler(object sender, DrawingAttributesReplacedEventArgs e);

#nullable restore annotations
