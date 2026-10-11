// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0. See ../DOTNET-WPF-LICENSE.txt.

using System;

#nullable disable
namespace System.Windows.Input.Manipulations;

/// <summary>Provides the total change and velocities of a completed manipulation.</summary>
public class Manipulation2DCompletedEventArgs : EventArgs
{
    /// <summary>Stores the origin x.</summary>
    private readonly float _originX;

    /// <summary>Stores the origin y.</summary>
    private readonly float _originY;

    /// <summary>Stores the velocities.</summary>
    private readonly ManipulationVelocities2D _velocities;

    /// <summary>Stores the total.</summary>
    private readonly ManipulationDelta2D _total;

    /// <summary>Initializes a new instance of the <see cref="Manipulation2DCompletedEventArgs"/> class.</summary>
    /// <param name="originX">The origin x.</param>
    /// <param name="originY">The origin y.</param>
    /// <param name="velocities">The velocities associated with this event.</param>
    /// <param name="total">The total associated with this event.</param>
    internal Manipulation2DCompletedEventArgs(
        float originX,
        float originY,
        ManipulationVelocities2D velocities,
        ManipulationDelta2D total)
    {
        _originX = originX;
        _originY = originY;
        _velocities = velocities;
        _total = total;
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

    /// <summary>Gets the final manipulation velocities.</summary>
    public ManipulationVelocities2D Velocities
    {
        get { return _velocities; }
    }

    /// <summary>Gets the total change since the manipulation started.</summary>
    public ManipulationDelta2D Total
    {
        get { return _total; }
    }
}
