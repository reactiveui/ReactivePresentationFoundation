// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.AutoGeneratingColumn"/> event.</summary>
public class DataGridAutoGeneratingColumnEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridAutoGeneratingColumnEventArgs"/> class.</summary>
    /// <param name="propertyName">The name of the property that the column displays.</param>
    /// <param name="propertyType">The type of the property that the column displays.</param>
    /// <param name="column">The column that was generated for the property.</param>
    public DataGridAutoGeneratingColumnEventArgs(string propertyName, Type propertyType, DataGridColumn column)
    {
        PropertyName = propertyName;
        PropertyType = propertyType;
        Column = column;
    }

    /// <summary>Gets or sets a value indicating whether the column should not be added to the grid.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets or sets the column that was generated for the property.</summary>
    public DataGridColumn Column { get; set; }

    /// <summary>Gets the descriptor of the property that the column displays.</summary>
    public object? PropertyDescriptor { get; protected set; }

    /// <summary>Gets the name of the property that the column displays.</summary>
    public string PropertyName { get; }

    /// <summary>Gets the type of the property that the column displays.</summary>
    public Type PropertyType { get; }
}
