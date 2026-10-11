// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Authorizes changes to a read-only dependency property.</summary>
public sealed class DependencyPropertyKey
{
    /// <summary>Initializes a new instance of the <see cref="DependencyPropertyKey"/> class.</summary>
    /// <param name="property">The property identity.</param>
    internal DependencyPropertyKey(DependencyProperty property) => DependencyProperty = property;

    /// <summary>Gets the read-only property identified by this key.</summary>
#nullable disable annotations
    public DependencyProperty DependencyProperty { get; }
#nullable restore annotations

    /// <summary>Registers metadata for a derived owner.</summary>
    /// <param name="forType">The derived owner type.</param>
    /// <param name="typeMetadata">The owner's metadata.</param>
#nullable disable annotations
    public void OverrideMetadata(Type forType, PropertyMetadata typeMetadata)
#nullable restore annotations
        => DependencyProperty.OverrideMetadata(forType, typeMetadata, this);
}
