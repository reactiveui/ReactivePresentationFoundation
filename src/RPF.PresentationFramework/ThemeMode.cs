// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

#nullable disable annotations

/// <summary>Describes the Fluent theme mode to apply to an application or window.</summary>
/// <remarks>
/// This is an experimental API and may be modified or removed in future releases.
/// Use the static properties Light, Dark, System, and None for predefined modes.
/// </remarks>
[Experimental("WPF0001")]
public readonly struct ThemeMode : IEquatable<ThemeMode>
{
    /// <summary>The stored mode name, or null for the default mode.</summary>
    private readonly string _value;

    /// <summary>Initializes a new instance of the <see cref="ThemeMode"/> struct.</summary>
    /// <param name="value">The name of the theme mode.</param>
    public ThemeMode(string value) => _value = value;

    /// <summary>Gets the None predefined theme mode.</summary>
    /// <remarks>This mode represents the default, with no Fluent theme requested.</remarks>
    public static ThemeMode None => new();

    /// <summary>Gets the Light predefined theme mode.</summary>
    public static ThemeMode Light => new("Light");

    /// <summary>Gets the Dark predefined theme mode.</summary>
    public static ThemeMode Dark => new("Dark");

    /// <summary>Gets the System predefined theme mode.</summary>
    public static ThemeMode System => new("System");

    /// <summary>Gets the name of the theme mode.</summary>
    public string Value => _value ?? "None";

    /// <summary>Checks whether two theme modes are equal.</summary>
    /// <param name="left">The first theme mode to compare.</param>
    /// <param name="right">The second theme mode to compare.</param>
    /// <returns>Whether the mode names are equal.</returns>
    public static bool operator ==(ThemeMode left, ThemeMode right) => left.Equals(right);

    /// <summary>Checks whether two theme modes are unequal.</summary>
    /// <param name="left">The first theme mode to compare.</param>
    /// <param name="right">The second theme mode to compare.</param>
    /// <returns>Whether the mode names are unequal.</returns>
    public static bool operator !=(ThemeMode left, ThemeMode right) => !left.Equals(right);

    /// <summary>Checks whether this instance is equal to another theme mode.</summary>
    /// <param name="other">The theme mode to compare.</param>
    /// <returns>Whether the mode names are equal.</returns>
    public bool Equals(ThemeMode other) => string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is ThemeMode other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => _value is not null ? StringComparer.Ordinal.GetHashCode(_value) : 0;

    /// <inheritdoc/>
    public override string ToString() => Value;
}

#nullable restore annotations
