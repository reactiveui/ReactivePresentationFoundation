// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Identifies the source and target types supported by a value converter.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class ValueConversionAttribute : Attribute
{
    /// <summary>Stores the source type declared by the converter.</summary>
    private readonly Type _sourceType;

    /// <summary>Stores the target type declared by the converter.</summary>
    private readonly Type _targetType;

    /// <summary>Stores the optional converter parameter type.</summary>
    private Type _parameterType;

    /// <summary>Initializes a new instance of the <see cref="ValueConversionAttribute"/> class.</summary>
    /// <param name="sourceType">The type the converter converts from.</param>
    /// <param name="targetType">The type the converter converts to.</param>
    /// <exception cref="ArgumentNullException">A source or target type is null.</exception>
    public ValueConversionAttribute(Type sourceType, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(sourceType);
        ArgumentNullException.ThrowIfNull(targetType);
        _sourceType = sourceType;
        _targetType = targetType;
    }

    /// <summary>Gets or sets the optional converter parameter type.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical metadata without compiler-generated accessor attributes.")]
    public Type ParameterType
    {
        get => _parameterType;
        set => _parameterType = value;
    }

    /// <summary>Gets the type the converter converts from.</summary>
    public Type SourceType => _sourceType;

    /// <summary>Gets the type the converter converts to.</summary>
    public Type TargetType => _targetType;

    /// <summary>Gets the identifier for this converter declaration.</summary>
    public override object TypeId => this;

    /// <summary>Returns a hash code based on the source and target types.</summary>
    /// <returns>The combined type hash code.</returns>
    public override int GetHashCode() => unchecked(SourceType.GetHashCode() + TargetType.GetHashCode());
}

#nullable restore annotations
