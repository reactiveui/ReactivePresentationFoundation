// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0. See ../DOTNET-WPF-LICENSE.txt.

using System;

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Provides an incremental manipulation and its cumulative change.</summary>
public class Manipulation2DDeltaEventArgs : EventArgs
{
    /// <summary>Stores the origin x.</summary>
    private readonly float _originX;

    /// <summary>Stores the origin y.</summary>
    private readonly float _originY;

    /// <summary>Stores the velocities.</summary>
    private readonly ManipulationVelocities2D _velocities;

    /// <summary>Stores the delta.</summary>
    private readonly ManipulationDelta2D _delta;

    /// <summary>Stores the cumulative.</summary>
    private readonly ManipulationDelta2D _cumulative;

    /// <summary>Initializes a new instance of the <see cref="Manipulation2DDeltaEventArgs"/> class.</summary>
    /// <param name="originX">The origin x.</param>
    /// <param name="originY">The origin y.</param>
    /// <param name="velocities">The velocities associated with this event.</param>
    /// <param name="delta">The delta associated with this event.</param>
    /// <param name="cumulative">The cumulative associated with this event.</param>
    internal Manipulation2DDeltaEventArgs(
        float originX,
        float originY,
        ManipulationVelocities2D velocities,
        ManipulationDelta2D delta,
        ManipulationDelta2D cumulative)
    {
        _originX = originX;
        _originY = originY;
        _velocities = velocities;
        _delta = delta;
        _cumulative = cumulative;
    }

    /// <summary>Gets the x-coordinate of the manipulation origin.</summary>
    public float OriginX
    {
        get { return _originX; }
    }

    /// <summary>Gets the y-coordinate of the manipulation origin.</summary>
    public float OriginY
    {
        get { return _originY; }
    }

    /// <summary>Gets the current manipulation velocities.</summary>
    public ManipulationVelocities2D Velocities
    {
        get { return _velocities; }
    }

    /// <summary>Gets the change since the preceding event.</summary>
    public ManipulationDelta2D Delta
    {
        get { return _delta; }
    }

    /// <summary>Gets the total change since the manipulation started.</summary>
    public ManipulationDelta2D Cumulative
    {
        get { return _cumulative; }
    }
}
