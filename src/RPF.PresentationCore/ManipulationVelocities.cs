// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Describes the linear, angular and expansion velocities of a manipulation.</summary>
public class ManipulationVelocities
{
    /// <summary>Initializes a new instance of the <see cref="ManipulationVelocities"/> class.</summary>
    /// <param name="linearVelocity">The translation velocity.</param>
    /// <param name="angularVelocity">The rotation velocity.</param>
    /// <param name="expansionVelocity">The scale velocity.</param>
    public ManipulationVelocities(Vector linearVelocity, double angularVelocity, Vector expansionVelocity)
    {
        LinearVelocity = linearVelocity;
        AngularVelocity = angularVelocity;
        ExpansionVelocity = expansionVelocity;
    }

    /// <summary>Gets the rotation velocity.</summary>
    public double AngularVelocity { get; }

    /// <summary>Gets the scale velocity.</summary>
    public Vector ExpansionVelocity { get; }

    /// <summary>Gets the translation velocity.</summary>
    public Vector LinearVelocity { get; }
}
