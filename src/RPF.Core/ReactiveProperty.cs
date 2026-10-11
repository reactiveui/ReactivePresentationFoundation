// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core;

/// <summary>A typed identity and default value for a portable reactive property.</summary>
/// <typeparam name = "T">The property's value type.</typeparam>
public sealed class ReactiveProperty<T>
{
    /// <summary>Stores the validate.</summary>
    private readonly Func<T, bool>? _validate;

    /// <summary>Initializes a new instance of the <see cref="ReactiveProperty{T}"/> class.</summary>
    /// <param name = "name">The diagnostic name.</param>
    /// <param name = "defaultValue">The default value.</param>
    public ReactiveProperty(string name, T defaultValue)
        : this(name, defaultValue, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReactiveProperty{T}"/> class.</summary>
    /// <param name = "name">The diagnostic property name.</param>
    /// <param name = "defaultValue">The value returned when no local value is present.</param>
    /// <param name = "validate">A predicate applied to the default and each assigned value.</param>
    public ReactiveProperty(string name, T defaultValue, Func<T, bool>? validate)
        : this(name, defaultValue, validate, EqualityComparer<T>.Default)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReactiveProperty{T}"/> class.</summary>
    /// <param name="name">The diagnostic property name.</param>
    /// <param name="defaultValue">The value returned without a local assignment.</param>
    /// <param name="validate">The optional admission predicate.</param>
    /// <param name="comparer">The host framework's value comparison.</param>
    internal ReactiveProperty(string name, T defaultValue, Func<T, bool>? validate, IEqualityComparer<T> comparer)
        : this(name, defaultValue, validate, comparer, allowWhitespace: false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ReactiveProperty{T}"/> class with host-specific name validation.</summary>
    /// <param name="name">The diagnostic property name.</param>
    /// <param name="defaultValue">The value returned without a local assignment.</param>
    /// <param name="validate">The optional admission predicate.</param>
    /// <param name="comparer">The host framework's value comparison.</param>
    /// <param name="allowWhitespace">Whether a nonempty whitespace name is valid for the host.</param>
    internal ReactiveProperty(string name, T defaultValue, Func<T, bool>? validate, IEqualityComparer<T> comparer, bool allowWhitespace)
    {
        if (allowWhitespace)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
        }
        else
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
        }

        Name = name;
        DefaultValue = defaultValue;
        _validate = validate;
        Comparer = comparer;
        Validate(defaultValue);
    }

    /// <summary>Gets the diagnostic name; identity is determined by this object, not the name.</summary>
    public string Name { get; }

    /// <summary>Gets the value used when there is no local assignment.</summary>
    public T DefaultValue { get; }

    /// <summary>Gets the value comparison selected by the owning framework.</summary>
    internal IEqualityComparer<T> Comparer { get; }

    /// <summary>Performs the validate operation.</summary>
    /// <param name = "value">The value.</param>
    internal void Validate(T value)
    {
        if (_validate is null || _validate(value))
        {
            return;
        }

        throw new ArgumentException($"The value is invalid for property '{Name}'.", nameof(value));
    }
}
