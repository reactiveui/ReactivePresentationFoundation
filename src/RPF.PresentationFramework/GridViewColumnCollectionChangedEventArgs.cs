// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewColumnCollectionChangedEventArgs.cs.
using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace System.Windows.Controls;

/// <summary>Describes a change of a <see cref="GridViewColumnCollection"/> or of one of its columns to the presenters of the rows.</summary>
internal sealed class GridViewColumnCollectionChangedEventArgs : NotifyCollectionChangedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollectionChangedEventArgs"/> class for a property change of a column.</summary>
    /// <param name="column">The column that changed.</param>
    /// <param name="propertyName">The name of the property that changed.</param>
    internal GridViewColumnCollectionChangedEventArgs(GridViewColumn column, string? propertyName)
        : base(NotifyCollectionChangedAction.Reset)
    {
        Column = column;
        PropertyName = propertyName;
    }

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollectionChangedEventArgs"/> class for a reset.</summary>
    /// <param name="action">The action, which is reset.</param>
    /// <param name="clearedColumns">The columns that were removed.</param>
    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn[] clearedColumns)
        : base(action) => ClearedColumns = Array.AsReadOnly(clearedColumns);

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollectionChangedEventArgs"/> class for an added or removed column.</summary>
    /// <param name="action">The action, which is add or remove.</param>
    /// <param name="changedItem">The column.</param>
    /// <param name="index">The display index of the column.</param>
    /// <param name="actualIndex">The index of the column in the order of creation.</param>
    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn changedItem, int index, int actualIndex)
        : base(action, changedItem, index) => ActualIndex = actualIndex;

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollectionChangedEventArgs"/> class for a replaced column.</summary>
    /// <param name="action">The action, which is replace.</param>
    /// <param name="newItem">The new column.</param>
    /// <param name="oldItem">The column that was replaced.</param>
    /// <param name="index">The display index of the column.</param>
    /// <param name="actualIndex">The index of the replaced column in the order of creation.</param>
    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn newItem, GridViewColumn oldItem, int index, int actualIndex)
        : base(action, newItem, oldItem, index) => ActualIndex = actualIndex;

    /// <summary>Initializes a new instance of the <see cref="GridViewColumnCollectionChangedEventArgs"/> class for a moved column.</summary>
    /// <param name="action">The action, which is move.</param>
    /// <param name="changedItem">The column.</param>
    /// <param name="index">The new display index.</param>
    /// <param name="oldIndex">The old display index.</param>
    /// <param name="actualIndex">The index of the column in the order of creation.</param>
    internal GridViewColumnCollectionChangedEventArgs(NotifyCollectionChangedAction action, GridViewColumn changedItem, int index, int oldIndex, int actualIndex)
        : base(action, changedItem, index, oldIndex) => ActualIndex = actualIndex;

    /// <summary>Gets the index of the column in the order of creation, or -1.</summary>
    internal int ActualIndex { get; } = -1;

    /// <summary>Gets the columns that a reset removed.</summary>
    internal ReadOnlyCollection<GridViewColumn>? ClearedColumns { get; }

    /// <summary>Gets the column whose property changed, or null for a change of the collection.</summary>
    internal GridViewColumn? Column { get; }

    /// <summary>Gets the name of the property of the column that changed.</summary>
    internal string? PropertyName { get; }
}
