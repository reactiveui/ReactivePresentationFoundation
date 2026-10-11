// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

#nullable disable annotations

/// <summary>Contains the base source and modifiers of a dependency property value.</summary>
[SuppressMessage("Compatibility", "PSH1014", Justification = "The canonical WPF struct is not readonly.")]
[SuppressMessage("Compatibility", "PSH1005", Justification = "The canonical WPF struct does not implement IEquatable<T>.")]
[SuppressMessage("Compatibility", "CA1066", Justification = "The canonical WPF struct does not implement IEquatable<T>.")]
[SuppressMessage("Compatibility", "SST1424", Justification = "Preserve canonical WPF backing field mutability.")]
[SuppressMessage("Compatibility", "RCS1169", Justification = "Preserve canonical WPF backing field mutability.")]
[SuppressMessage("Compatibility", "SST1460", Justification = "Canonical WPF members do not have readonly metadata.")]
public struct ValueSource
{
    /// <summary>The base property value source.</summary>
    private BaseValueSource _baseValueSource;

    /// <summary>Whether the value came from an expression.</summary>
    private bool _isExpression;

    /// <summary>Whether the value came from an animation.</summary>
    private bool _isAnimated;

    /// <summary>Whether the value was coerced.</summary>
    private bool _isCoerced;

    /// <summary>Whether the value was set by SetCurrentValue.</summary>
    private bool _isCurrent;

    /// <summary>Initializes a new instance of the <see cref="ValueSource"/> struct.</summary>
    /// <param name="source">The internal base source.</param>
    /// <param name="isExpression">Whether the value came from an expression.</param>
    /// <param name="isAnimated">Whether the value came from an animation.</param>
    /// <param name="isCoerced">Whether the value was coerced.</param>
    /// <param name="isCurrent">Whether the value was set by SetCurrentValue.</param>
    [SuppressMessage("Style", "SST2241", Justification = "Preserve canonical WPF constructor and explicit property accessor metadata.")]
    internal ValueSource(BaseValueSourceInternal source, bool isExpression, bool isAnimated, bool isCoerced, bool isCurrent)
    {
        _baseValueSource = (BaseValueSource)source;
        _isExpression = isExpression;
        _isAnimated = isAnimated;
        _isCoerced = isCoerced;
        _isCurrent = isCurrent;
    }

    /// <summary>Gets the base value source.</summary>
    public BaseValueSource BaseValueSource
    {
        get => _baseValueSource;
    }

    /// <summary>Gets a value indicating whether the value came from an expression.</summary>
    public bool IsExpression
    {
        get => _isExpression;
    }

    /// <summary>Gets a value indicating whether the value came from an animation.</summary>
    public bool IsAnimated
    {
        get => _isAnimated;
    }

    /// <summary>Gets a value indicating whether the value was coerced.</summary>
    public bool IsCoerced
    {
        get => _isCoerced;
    }

    /// <summary>Gets a value indicating whether the value was set by SetCurrentValue.</summary>
    public bool IsCurrent
    {
        get => _isCurrent;
    }

    /// <summary>Compares the base source and expression, animation, and coercion flags.</summary>
    /// <param name="vs1">The first value source.</param>
    /// <param name="vs2">The second value source.</param>
    /// <returns>Whether the compared components are equal.</returns>
    public static bool operator ==(ValueSource vs1, ValueSource vs2) => vs1.Equals(vs2);

    /// <summary>Compares the base source and expression, animation, and coercion flags for inequality.</summary>
    /// <param name="vs1">The first value source.</param>
    /// <param name="vs2">The second value source.</param>
    /// <returns>Whether any compared component differs.</returns>
    public static bool operator !=(ValueSource vs1, ValueSource vs2) => !vs1.Equals(vs2);

    /// <summary>Returns the hash code of the base source.</summary>
    /// <returns>The base source hash code.</returns>
    [SuppressMessage("Style", "SST1482", Justification = "Canonical WPF hashes only the stored base source.")]
    public override int GetHashCode() => _baseValueSource.GetHashCode();

    /// <summary>Compares the base source and expression, animation, and coercion flags.</summary>
    /// <param name="o">The object to compare.</param>
    /// <returns>Whether the object is a value source with matching compared components.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF names this Equals parameter o.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Canonical WPF names this Equals parameter o.")]
    [SuppressMessage("Naming", "SST1305", Justification = "Canonical WPF names this Equals parameter o.")]
    public override bool Equals(object o) =>
        o is ValueSource that &&
        _baseValueSource == that._baseValueSource &&
        _isExpression == that._isExpression &&
        _isAnimated == that._isAnimated &&
        _isCoerced == that._isCoerced;
}

#nullable restore annotations
