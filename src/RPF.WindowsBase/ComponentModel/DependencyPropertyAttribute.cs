// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace MS.Internal.ComponentModel;

/// <summary>Certifies the property registration represented by a component descriptor.</summary>
[AttributeUsage(AttributeTargets.Property)]
internal sealed class DependencyPropertyAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="DependencyPropertyAttribute"/> class.</summary>
    /// <param name="property">The registered identity.</param>
    /// <param name="attached">Whether the descriptor is attached.</param>
    internal DependencyPropertyAttribute(DependencyProperty property, bool attached)
    {
        DependencyProperty = property;
        IsAttached = attached;
    }

    /// <summary>Gets the certified identity.</summary>
    internal DependencyProperty DependencyProperty { get; }

    /// <summary>Gets whether the identity is attached.</summary>
    internal bool IsAttached { get; }
}
