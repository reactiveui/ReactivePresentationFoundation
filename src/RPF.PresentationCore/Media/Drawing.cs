// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes retained drawing content.</summary>
public abstract class Drawing : Animatable
{
    /// <summary>Initializes a new instance of the <see cref="Drawing"/> class.</summary>
    internal Drawing()
    {
    }

    /// <summary>Gets the bounds of the drawing's rendered content.</summary>
    public Rect Bounds
    {
        get
        {
            ReadPreamble();
            return GetBoundsCore();
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new Drawing Clone() => (Drawing)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new Drawing CloneCurrentValue() => (Drawing)base.CloneCurrentValue();

    /// <summary>Computes bounds for the concrete drawing content.</summary>
    /// <returns>The bounds of the rendered content.</returns>
    internal abstract Rect GetBoundsCore();
}
