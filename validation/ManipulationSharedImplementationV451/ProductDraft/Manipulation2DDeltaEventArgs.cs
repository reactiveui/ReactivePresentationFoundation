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
    private readonly float originX;
    private readonly float originY;
    private readonly ManipulationVelocities2D velocities;
    private readonly ManipulationDelta2D delta;
    private readonly ManipulationDelta2D cumulative;

    internal Manipulation2DDeltaEventArgs(
        float originX,
        float originY,
        ManipulationVelocities2D velocities,
        ManipulationDelta2D delta,
        ManipulationDelta2D cumulative)
    {
        this.originX = originX;
        this.originY = originY;
        this.velocities = velocities;
        this.delta = delta;
        this.cumulative = cumulative;
    }

    /// <summary>Gets the x-coordinate of the manipulation origin.</summary>
    public float OriginX
    {
        get { return this.originX; }
    }

    /// <summary>Gets the y-coordinate of the manipulation origin.</summary>
    public float OriginY
    {
        get { return this.originY; }
    }

    /// <summary>Gets the current manipulation velocities.</summary>
    public ManipulationVelocities2D Velocities
    {
        get { return this.velocities; }
    }

    /// <summary>Gets the change since the preceding event.</summary>
    public ManipulationDelta2D Delta
    {
        get { return this.delta; }
    }

    /// <summary>Gets the total change since the manipulation started.</summary>
    public ManipulationDelta2D Cumulative
    {
        get { return this.cumulative; }
    }
}
