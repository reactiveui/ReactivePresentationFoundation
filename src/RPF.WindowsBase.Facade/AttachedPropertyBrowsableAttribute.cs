// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows;

#nullable disable

/// <summary>Provides the base class for attributes that determine attached property browsability.</summary>
public abstract class AttachedPropertyBrowsableAttribute : Attribute
{
    /// <summary>Gets a value indicating whether results from attributes of the same type are combined with logical OR.</summary>
    internal virtual bool UnionResults => false;

    /// <summary>Determines whether an attached property is browsable on an object.</summary>
    /// <param name="d">The target dependency object.</param>
    /// <param name="dp">The attached dependency property.</param>
    /// <returns>Whether the property is browsable.</returns>
    internal abstract bool IsBrowsable(DependencyObject d, DependencyProperty dp);
}
