// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Logical orientation members of <see cref="Panel"/>.</summary>
public abstract partial class Panel
{
    /// <summary>Gets a value indicating whether this panel lays out along a single logical axis.</summary>
    public bool HasLogicalOrientationPublic => HasLogicalOrientation;

    /// <summary>Gets the logical orientation of this panel.</summary>
    public Orientation LogicalOrientationPublic => LogicalOrientation;

    /// <summary>Gets a value indicating whether this panel lays out along a single logical axis.</summary>
    protected internal virtual bool HasLogicalOrientation => false;

    /// <summary>Gets the logical orientation of this panel.</summary>
    protected internal virtual Orientation LogicalOrientation => Orientation.Vertical;

    /// <summary>Gets whether the children collection needs to be serialized.</summary>
    /// <returns><see langword="true"/> when the panel has children and is not an items host.</returns>
    protected internal bool ShouldSerializeChildren() => !IsItemsHost && Children.Count > 0;
}
