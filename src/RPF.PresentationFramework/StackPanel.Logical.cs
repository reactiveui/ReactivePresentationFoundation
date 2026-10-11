// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Logical orientation overrides of <see cref="StackPanel"/>.</summary>
public partial class StackPanel
{
    /// <inheritdoc/>
    protected internal override bool HasLogicalOrientation => true;

    /// <inheritdoc/>
    protected internal override Orientation LogicalOrientation => Orientation;
}
