// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Carries the property descriptor of a column that the grid generates.</summary>
internal sealed class GeneratingColumnEventArgs : DataGridAutoGeneratingColumnEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="GeneratingColumnEventArgs"/> class.</summary>
    /// <param name="property">The property that the column shows.</param>
    /// <param name="column">The generated column.</param>
    public GeneratingColumnEventArgs(ItemPropertyInfo property, DataGridColumn column)
        : base(property.Name, property.PropertyType, column) => PropertyDescriptor = property.Descriptor;
}
