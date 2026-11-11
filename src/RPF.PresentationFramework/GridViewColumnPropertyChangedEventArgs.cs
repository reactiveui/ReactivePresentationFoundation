// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Describes a property change of a column inside a <see cref="GridViewColumnCollection"/>.</summary>
internal sealed class GridViewColumnPropertyChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="GridViewColumnPropertyChangedEventArgs"/> class.</summary>
    /// <param name="column">The column that changed.</param>
    /// <param name="propertyName">The name of the changed property.</param>
    internal GridViewColumnPropertyChangedEventArgs(GridViewColumn column, string? propertyName)
    {
        Column = column;
        PropertyName = propertyName;
    }

    /// <summary>Gets the column that changed.</summary>
    internal GridViewColumn Column { get; }

    /// <summary>Gets the name of the changed property.</summary>
    internal string? PropertyName { get; }
}
