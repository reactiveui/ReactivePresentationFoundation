// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes the center and radius of a manipulation pivot.</summary>
public class ManipulationPivot
{
    /// <summary>Initializes a new instance of the <see cref="ManipulationPivot"/> class with a default center and radius.</summary>
    public ManipulationPivot()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ManipulationPivot"/> class.</summary>
    /// <param name="center">The pivot center.</param>
    /// <param name="radius">The pivot radius.</param>
    public ManipulationPivot(Point center, double radius)
    {
        Center = center;
        Radius = radius;
    }

    /// <summary>Gets or sets the pivot center.</summary>
    public Point Center { get; set; }

    /// <summary>Gets or sets the pivot radius.</summary>
    public double Radius { get; set; }
}
