// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Drawing;
using System.Runtime.CompilerServices;

namespace System.Windows.Nrbf;

/// <summary>Reaches the private state of <see cref="Color"/> that the .NET remoting binary format carries, without reflection.</summary>
internal static class ColorFields
{
    /// <summary>Gets the name of a named color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>A reference to the name, or null for a color that has no name.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "name")]
    internal static extern ref string? Name(ref Color color);

    /// <summary>Gets the ARGB value of a color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>A reference to the value.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "value")]
    internal static extern ref long Value(ref Color color);

    /// <summary>Gets the known color of a color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>A reference to the known color.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "knownColor")]
    internal static extern ref short KnownColor(ref Color color);

    /// <summary>Gets the state flags of a color.</summary>
    /// <param name="color">The color.</param>
    /// <returns>A reference to the state.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "state")]
    internal static extern ref short State(ref Color color);

    /// <summary>Creates a color from its private state.</summary>
    /// <param name="value">The ARGB value.</param>
    /// <param name="state">The state flags.</param>
    /// <param name="name">The name.</param>
    /// <param name="knownColor">The known color.</param>
    /// <returns>The color.</returns>
    [UnsafeAccessor(UnsafeAccessorKind.Constructor)]
    internal static extern Color Create(long value, short state, string? name, KnownColor knownColor);
}
