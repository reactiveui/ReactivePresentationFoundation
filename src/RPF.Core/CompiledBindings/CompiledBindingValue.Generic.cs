// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Distinguishes an available typed value, including null, from an unavailable source route.</summary>
/// <typeparam name="T">The value type.</typeparam>
public readonly struct CompiledBindingValue<T> : IEquatable<CompiledBindingValue<T>>
{
    /// <summary>Initializes a new instance of the <see cref="CompiledBindingValue{T}"/> struct.</summary>
    /// <param name="value">The available value.</param>
    public CompiledBindingValue(T value)
    {
        Value = value;
        HasValue = true;
    }

    /// <summary>Gets whether the route produced a value.</summary>
    public bool HasValue { get; }

    /// <summary>Gets the value when <see cref="HasValue"/> is true.</summary>
    public T Value { get; }

    /// <summary>Compares availability and typed values.</summary>
    /// <param name="left">The first result.</param>
    /// <param name="right">The second result.</param>
    /// <returns>Whether both results are equal.</returns>
    public static bool operator ==(CompiledBindingValue<T> left, CompiledBindingValue<T> right) => left.Equals(right);

    /// <summary>Compares availability and typed values for inequality.</summary>
    /// <param name="left">The first result.</param>
    /// <param name="right">The second result.</param>
    /// <returns>Whether the results differ.</returns>
    public static bool operator !=(CompiledBindingValue<T> left, CompiledBindingValue<T> right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(CompiledBindingValue<T> other) => HasValue == other.HasValue && (!HasValue || EqualityComparer<T>.Default.Equals(Value, other.Value));

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is CompiledBindingValue<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HasValue ? HashCode.Combine(true, Value) : 0;
}
