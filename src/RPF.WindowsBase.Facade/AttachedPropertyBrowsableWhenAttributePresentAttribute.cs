// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0 AttachedPropertyBrowsableWhenAttributePresentAttribute.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

#nullable disable

/// <summary>Declares that an attached property is browsable when the target object has a nondefault attribute of the specified type.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class AttachedPropertyBrowsableWhenAttributePresentAttribute : AttachedPropertyBrowsableAttribute
{
    /// <summary>Stores the attribute type required on the target object.</summary>
    [SuppressMessage("Style", "RCS1169", Justification = "Preserve the canonical WPF mutable private field.")]
    [SuppressMessage("Style", "SST1424", Justification = "Preserve the canonical WPF mutable private field.")]
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)]
    private Type _attributeType;

    /// <summary>Initializes a new instance of the <see cref="AttachedPropertyBrowsableWhenAttributePresentAttribute"/> class.</summary>
    /// <param name="attributeType">The attribute type whose nondefault presence makes the attached property browsable.</param>
    public AttachedPropertyBrowsableWhenAttributePresentAttribute(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicFields)] Type attributeType)
    {
        ArgumentNullException.ThrowIfNull(attributeType);
        _attributeType = attributeType;
    }

    /// <summary>Gets the attribute type required on the target object.</summary>
    public Type AttributeType => _attributeType;

    /// <inheritdoc/>
    public override bool Equals(object obj)
    {
        if (obj is not AttachedPropertyBrowsableWhenAttributePresentAttribute other)
        {
            return false;
        }

        return _attributeType == other._attributeType;
    }

    /// <inheritdoc/>
    [SuppressMessage("Reliability", "SST1482", Justification = "The canonical WPF field is private and assigned only during construction.")]
    public override int GetHashCode() => _attributeType.GetHashCode();

    /// <inheritdoc/>
    internal override bool IsBrowsable(DependencyObject d, DependencyProperty dp)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(dp);

        Attribute attribute = RPF.RuntimeTypeRegistry.GetAttributesForInstance(d)[_attributeType];
        return attribute?.IsDefaultAttribute() == false;
    }
}
