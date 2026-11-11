// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Effects;

/// <summary>A minimal base-type stand-in used only to isolate constructor metadata from the framework graph.</summary>
public abstract class ShaderEffect
{
    /// <summary>Gets a fixture identity marker.</summary>
    public abstract int FixtureIdentity { get; }

    /// <summary>Invokes the exact production registry through a minimal clone-construction wrapper.</summary>
    /// <returns>The new effect.</returns>
    public ShaderEffect Clone() => RPF.ShaderEffectTypeRegistry.Create(GetType());
}
