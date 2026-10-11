// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes the change in a manipulation's translation, rotation, scale and expansion.</summary>
public class ManipulationDelta
{
    /// <summary>Initializes a new instance of the <see cref="ManipulationDelta"/> class.</summary>
    /// <param name="translation">The change in position.</param>
    /// <param name="rotation">The change in rotation, in degrees.</param>
    /// <param name="scale">The change in scale.</param>
    /// <param name="expansion">The change in expansion.</param>
    public ManipulationDelta(Vector translation, double rotation, Vector scale, Vector expansion)
    {
        Translation = translation;
        Rotation = rotation;
        Scale = scale;
        Expansion = expansion;
    }

    /// <summary>Gets the change in expansion.</summary>
    public Vector Expansion { get; }

    /// <summary>Gets the change in rotation, in degrees.</summary>
    public double Rotation { get; }

    /// <summary>Gets the change in scale.</summary>
    public Vector Scale { get; }

    /// <summary>Gets the change in position.</summary>
    public Vector Translation { get; }
}
