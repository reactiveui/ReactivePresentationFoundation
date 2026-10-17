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
    private readonly float originX;
    private readonly float originY;
    private readonly ManipulationVelocities2D velocities;
    private readonly ManipulationDelta2D total;

    internal Manipulation2DCompletedEventArgs(
        float originX,
        float originY,
        ManipulationVelocities2D velocities,
        ManipulationDelta2D total)
    {
        this.originX = originX;
        this.originY = originY;
        this.velocities = velocities;
        this.total = total;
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

    /// <summary>Gets the final manipulation velocities.</summary>
    public ManipulationVelocities2D Velocities
    {
        get { return this.velocities; }
    }

    /// <summary>Gets the total change since the manipulation started.</summary>
    public ManipulationDelta2D Total
    {
        get { return this.total; }
    }
}
