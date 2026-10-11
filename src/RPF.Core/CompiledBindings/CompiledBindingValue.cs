// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Creates available compiled-binding results with type inference.</summary>
public static class CompiledBindingValue
{
    /// <summary>Wraps a successful source read.</summary>
    /// <typeparam name="T">The source value type.</typeparam>
    /// <param name="value">The source value.</param>
    /// <returns>An available result.</returns>
    public static CompiledBindingValue<T> From<T>(T value) => new(value);
}
