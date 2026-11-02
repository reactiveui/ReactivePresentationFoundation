// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Ink;

#nullable disable annotations

/// <summary>Provides data for a change to the strokes of a stroke collection.</summary>
public class StrokeCollectionChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="StrokeCollectionChangedEventArgs"/> class.</summary>
    /// <param name="added">The strokes that were added.</param>
    /// <param name="removed">The strokes that were removed.</param>
    public StrokeCollectionChangedEventArgs(StrokeCollection added, StrokeCollection removed)
    {
        Added = added;
        Removed = removed;
    }

    /// <summary>Gets the strokes that were added.</summary>
    public StrokeCollection Added { get; }

    /// <summary>Gets the strokes that were removed.</summary>
    public StrokeCollection Removed { get; }
}

/// <summary>Represents the method that handles a change to the strokes of a stroke collection.</summary>
/// <param name="sender">The object that raised the event.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserve the canonical public WPF StrokeCollectionChangedEventHandler delegate name.")]
public delegate void StrokeCollectionChangedEventHandler(object sender, StrokeCollectionChangedEventArgs e);

#nullable restore annotations
