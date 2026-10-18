// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows;

#nullable disable

/// <summary>Declares that an attached property is browsable for dependency objects of the specified type.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class AttachedPropertyBrowsableForTypeAttribute : AttachedPropertyBrowsableAttribute
{
    /// <summary>Stores the requested target type.</summary>
    private readonly Type _targetType;

    /// <summary>Caches the target dependency object type.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1305", Justification = "Preserves the canonical .NET WPF source field name used by reflection validation.")]
    private DependencyObjectType _dTargetType;

    /// <summary>Records whether the target type has been checked, including rejected types.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1305", Justification = "Preserves the canonical .NET WPF source field name used by reflection validation.")]
    private bool _dTargetTypeChecked;

    /// <summary>Initializes a new instance of the <see cref="AttachedPropertyBrowsableForTypeAttribute"/> class.</summary>
    /// <param name="targetType">The type for which the property is browsable.</param>
    public AttachedPropertyBrowsableForTypeAttribute(Type targetType)
    {
        ArgumentNullException.ThrowIfNull(targetType);
        _targetType = targetType;
    }

    /// <summary>Gets the specified target type.</summary>
    public Type TargetType => _targetType;

    /// <inheritdoc/>
    public override object TypeId => this;

    /// <summary>Gets a value indicating whether matching attributes are combined with logical OR.</summary>
    internal override bool UnionResults => true;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is AttachedPropertyBrowsableForTypeAttribute other && _targetType == other._targetType;

    /// <inheritdoc/>
    public override int GetHashCode() => _targetType.GetHashCode();

    /// <inheritdoc/>
    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);
        if (!_dTargetTypeChecked)
        {
            try
            {
                _dTargetType = DependencyObjectType.FromSystemType(_targetType);
            }
            catch (ArgumentException)
            {
                // Canonical WPF treats unrelated types as non-browsable and caches this failure.
            }

            _dTargetTypeChecked = true;
        }

        return _dTargetType?.IsInstanceOfType(d) == true;
    }
}
