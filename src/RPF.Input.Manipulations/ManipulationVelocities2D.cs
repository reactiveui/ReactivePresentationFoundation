// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0. See ../DOTNET-WPF-LICENSE.txt.

using System;

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Represents velocities calculated by the manipulation and inertia processors.</summary>
public class ManipulationVelocities2D
{
    /// <summary>Contains a velocity object with every component set to zero.</summary>
    public static readonly ManipulationVelocities2D Zero = new(0, 0, 0, 0);

    /// <summary>Stores the linear velocity x.</summary>
    private readonly Lazy<float> _linearVelocityX;

    /// <summary>Stores the linear velocity y.</summary>
    private readonly Lazy<float> _linearVelocityY;

    /// <summary>Stores the angular velocity.</summary>
    private readonly Lazy<float> _angularVelocity;

    /// <summary>Stores the expansion velocity.</summary>
    private readonly Lazy<float> _expansionVelocity;

    /// <summary>Initializes a new instance of the <see cref="ManipulationVelocities2D"/> class.</summary>
    /// <param name="linearVelocityX">The linear velocity x.</param>
    /// <param name="linearVelocityY">The linear velocity y.</param>
    /// <param name="angularVelocity">The angular velocity.</param>
    /// <param name="expansionVelocity">The expansion velocity.</param>
    internal ManipulationVelocities2D(
        float linearVelocityX,
        float linearVelocityY,
        float angularVelocity,
        float expansionVelocity)
    {
        _linearVelocityX = new(linearVelocityX);
        _linearVelocityY = new(linearVelocityY);
        _angularVelocity = new(angularVelocity);
        _expansionVelocity = new(expansionVelocity);
    }

    /// <summary>Initializes a new instance of the <see cref="ManipulationVelocities2D"/> class.</summary>
    /// <param name="getLinearVelocityX">The get linear velocity x.</param>
    /// <param name="getLinearVelocityY">The get linear velocity y.</param>
    /// <param name="getAngularVelocity">The get angular velocity.</param>
    /// <param name="getExpansionVelocity">The get expansion velocity.</param>
    internal ManipulationVelocities2D(
        Func<float> getLinearVelocityX,
        Func<float> getLinearVelocityY,
        Func<float> getAngularVelocity,
        Func<float> getExpansionVelocity)
    {
        _linearVelocityX = new(getLinearVelocityX);
        _linearVelocityY = new(getLinearVelocityY);
        _angularVelocity = new(getAngularVelocity);
        _expansionVelocity = new(getExpansionVelocity);
    }

    /// <summary>Gets the x-axis velocity, in coordinate units per millisecond.</summary>
    public float LinearVelocityX
    {
        get { return _linearVelocityX.Value; }
    }

    /// <summary>Gets the y-axis velocity, in coordinate units per millisecond.</summary>
    public float LinearVelocityY
    {
        get { return _linearVelocityY.Value; }
    }

    /// <summary>Gets the angular velocity, in radians per millisecond.</summary>
    public float AngularVelocity
    {
        get { return _angularVelocity.Value; }
    }

    /// <summary>Gets the x-axis expansion velocity, in coordinate units per millisecond.</summary>
    public float ExpansionVelocityX
    {
        get { return _expansionVelocity.Value; }
    }

    /// <summary>Gets the y-axis expansion velocity, in coordinate units per millisecond.</summary>
    public float ExpansionVelocityY
    {
        get { return _expansionVelocity.Value; }
    }
}
