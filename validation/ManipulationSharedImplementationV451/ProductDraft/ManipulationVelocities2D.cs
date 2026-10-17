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
    private readonly Lazy<float> linearVelocityX;
    private readonly Lazy<float> linearVelocityY;
    private readonly Lazy<float> angularVelocity;
    private readonly Lazy<float> expansionVelocity;

    /// <summary>Contains a velocity object with every component set to zero.</summary>
    public static readonly ManipulationVelocities2D Zero = new ManipulationVelocities2D(0, 0, 0, 0);

    internal ManipulationVelocities2D(
        float linearVelocityX,
        float linearVelocityY,
        float angularVelocity,
        float expansionVelocity)
    {
        this.linearVelocityX = new Lazy<float>(linearVelocityX);
        this.linearVelocityY = new Lazy<float>(linearVelocityY);
        this.angularVelocity = new Lazy<float>(angularVelocity);
        this.expansionVelocity = new Lazy<float>(expansionVelocity);
    }

    internal ManipulationVelocities2D(
        Func<float> getLinearVelocityX,
        Func<float> getLinearVelocityY,
        Func<float> getAngularVelocity,
        Func<float> getExpansionVelocity)
    {
        this.linearVelocityX = new Lazy<float>(getLinearVelocityX);
        this.linearVelocityY = new Lazy<float>(getLinearVelocityY);
        this.angularVelocity = new Lazy<float>(getAngularVelocity);
        this.expansionVelocity = new Lazy<float>(getExpansionVelocity);
    }

    /// <summary>Gets the x-axis velocity, in coordinate units per millisecond.</summary>
    public float LinearVelocityX
    {
        get { return this.linearVelocityX.Value; }
    }

    /// <summary>Gets the y-axis velocity, in coordinate units per millisecond.</summary>
    public float LinearVelocityY
    {
        get { return this.linearVelocityY.Value; }
    }

    /// <summary>Gets the angular velocity, in radians per millisecond.</summary>
    public float AngularVelocity
    {
        get { return this.angularVelocity.Value; }
    }

    /// <summary>Gets the x-axis expansion velocity, in coordinate units per millisecond.</summary>
    public float ExpansionVelocityX
    {
        get { return this.expansionVelocity.Value; }
    }

    /// <summary>Gets the y-axis expansion velocity, in coordinate units per millisecond.</summary>
    public float ExpansionVelocityY
    {
        get { return this.expansionVelocity.Value; }
    }
}

/// <summary>Stores an explicit value or evaluates and caches a value on its first successful read.</summary>
/// <remarks>This source-local helper is not thread-safe.</remarks>
internal class Lazy<T>
{
    private Func<T> getValue;
    private T value;
    private bool gotValue;

    public Lazy(Func<T> getValue)
    {
        this.getValue = getValue;
        this.gotValue = false;
    }

    public Lazy(T value)
    {
        this.value = value;
        this.gotValue = true;
    }

    public T Value
    {
        get
        {
            if (!this.gotValue)
            {
                this.value = getValue();
                this.getValue = null;
                this.gotValue = true;
            }

            return this.value;
        }
    }
}
