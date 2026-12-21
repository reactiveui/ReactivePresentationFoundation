// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs
// (LogicalChildren and GridChildrenCollectionEnumeratorSimple).
using System.Collections;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Provides the logical children of a grid: its column and row definitions, then its children.</summary>
public partial class Grid
{
    /// <summary>Gets the logical children: the column definitions, the row definitions and then the children, which an items host omits.</summary>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            var children = OwnedLogicalChildren;
            var columns = _columnDefinitions;
            var rows = _rowDefinitions;
            return children is null && columns is not { Count: > 0 } && rows is not { Count: > 0 }
                ? EmptyLogicalChildren
                : new LogicalChildrenEnumerator(columns?.Store, rows?.Store, children);
        }
    }

    /// <summary>Enumerates the column definitions, the row definitions and the children in WPF's order and fails once a definition collection changes.</summary>
    private sealed class LogicalChildrenEnumerator : IEnumerator
    {
        /// <summary>The phase after the last one.</summary>
        private const int Finished = 3;

        /// <summary>The phase of the children.</summary>
        private const int ChildrenPhase = 2;

        /// <summary>The column definitions, or null when the grid has none.</summary>
        private readonly GridDefinitionStore<ColumnDefinition> _columns;

        /// <summary>The row definitions, or null when the grid has none.</summary>
        private readonly GridDefinitionStore<RowDefinition> _rows;

        /// <summary>The children, or null when they are not logical children.</summary>
        private readonly UIElementCollection _children;

        /// <summary>The number of children when the enumerator was created.</summary>
        private readonly int _childCount;

        /// <summary>The version of the column definitions when the enumerator was created.</summary>
        private readonly int _columnVersion;

        /// <summary>The version of the row definitions when the enumerator was created.</summary>
        private readonly int _rowVersion;

        /// <summary>The phase: -1 before the start, then columns, rows, children and <see cref="Finished"/>.</summary>
        private int _phase = -1;

        /// <summary>The position in the column definitions.</summary>
        private int _columnIndex = -1;

        /// <summary>The position in the row definitions.</summary>
        private int _rowIndex = -1;

        /// <summary>The position of the next child.</summary>
        private int _childIndex;

        /// <summary>The current child.</summary>
        private object _current;

        /// <summary>Initializes a new instance of the <see cref="LogicalChildrenEnumerator"/> class.</summary>
        /// <param name="columns">The column definitions, or null.</param>
        /// <param name="rows">The row definitions, or null.</param>
        /// <param name="children">The children, or null when they are not logical children.</param>
        internal LogicalChildrenEnumerator(GridDefinitionStore<ColumnDefinition> columns, GridDefinitionStore<RowDefinition> rows, UIElementCollection children)
        {
            _columns = columns;
            _rows = rows;
            _children = children;
            _childCount = children?.Count ?? 0;
            _columnVersion = columns?.Version ?? -1;
            _rowVersion = rows?.Version ?? -1;
        }

        /// <inheritdoc/>
        public object Current
        {
            get
            {
                if (_phase == -1)
                {
                    throw new InvalidOperationException("Enumeration has not started. Call MoveNext.");
                }

                if (_phase >= Finished)
                {
                    throw new InvalidOperationException("Enumeration already finished.");
                }

                return _current;
            }
        }

        /// <inheritdoc/>
        public bool MoveNext()
        {
            while (_phase < Finished)
            {
                if (MoveWithinPhase())
                {
                    return true;
                }

                _phase++;
            }

            return false;
        }

        /// <inheritdoc/>
        public void Reset()
        {
            _phase = -1;
            _current = null;
            ResetDefinitions(_columns, _columnVersion, ref _columnIndex);
            ResetDefinitions(_rows, _rowVersion, ref _rowIndex);
            _childIndex = 0;
        }

        /// <summary>Moves a definition position as the WPF definition enumerator does.</summary>
        /// <typeparam name="T">The definition type.</typeparam>
        /// <param name="store">The definitions, or null.</param>
        /// <param name="version">The version captured at creation.</param>
        /// <param name="index">The position.</param>
        /// <param name="current">Receives the definition.</param>
        /// <returns>Whether a definition was reached.</returns>
        private static bool MoveDefinitions<T>(GridDefinitionStore<T> store, int version, ref int index, ref object current)
            where T : DefinitionBase
        {
            if (store is null)
            {
                return false;
            }

            ValidateVersion(store, version);
            if (index < store.Count - 1)
            {
                index++;
                current = store.Items[index];
                return true;
            }

            index = store.Count;
            return false;
        }

        /// <summary>Resets a definition position, which fails once the definitions changed.</summary>
        /// <typeparam name="T">The definition type.</typeparam>
        /// <param name="store">The definitions, or null.</param>
        /// <param name="version">The version captured at creation.</param>
        /// <param name="index">The position.</param>
        private static void ResetDefinitions<T>(GridDefinitionStore<T> store, int version, ref int index)
            where T : DefinitionBase
        {
            if (store is null)
            {
                return;
            }

            ValidateVersion(store, version);
            index = -1;
        }

        /// <summary>Rejects enumeration after the definitions changed.</summary>
        /// <typeparam name="T">The definition type.</typeparam>
        /// <param name="store">The definitions.</param>
        /// <param name="version">The version captured at creation.</param>
        private static void ValidateVersion<T>(GridDefinitionStore<T> store, int version)
            where T : DefinitionBase
        {
            if (store.Version != version)
            {
                throw new InvalidOperationException("Collection was modified; enumeration operation may not execute.");
            }
        }

        /// <summary>Moves within the current phase.</summary>
        /// <returns>Whether a child was reached.</returns>
        private bool MoveWithinPhase() => _phase switch
        {
            0 => MoveDefinitions(_columns, _columnVersion, ref _columnIndex, ref _current),
            1 => MoveDefinitions(_rows, _rowVersion, ref _rowIndex, ref _current),
            ChildrenPhase => MoveChild(),
            _ => false,
        };

        /// <summary>Moves to the next child that existed when the enumerator was created.</summary>
        /// <returns>Whether a child was reached.</returns>
        private bool MoveChild()
        {
            if (_childIndex >= _childCount)
            {
                return false;
            }

            _current = _children[_childIndex];
            _childIndex++;
            return true;
        }
    }
}
#nullable restore annotations
