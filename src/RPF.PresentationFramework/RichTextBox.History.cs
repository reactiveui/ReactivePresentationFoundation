// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Keeps the editor states that undo and redo return to.</content>
public partial class RichTextBox
{
    /// <summary>Holds editor states, newest on top, and drops the oldest without copying the others.</summary>
    private sealed class StateStack
    {
        /// <summary>The number of states that an empty stack makes room for.</summary>
        private const int InitialCapacity = 8;

        /// <summary>The factor by which a full ring grows.</summary>
        private const int GrowthFactor = 2;

        /// <summary>The message of the exception for a stack without states.</summary>
        private const string EmptyMessage = "The history is empty.";

        /// <summary>The ring of states, whose length is a power of two.</summary>
        private EditorState?[] _items = new EditorState?[InitialCapacity];

        /// <summary>The index of the oldest state.</summary>
        private int _head;

        /// <summary>Gets the number of states.</summary>
        internal int Count { get; private set; }

        /// <summary>Adds a state on top.</summary>
        /// <param name="state">The state.</param>
        internal void Push(EditorState state)
        {
            if (Count == _items.Length)
            {
                Grow();
            }

            _items[(_head + Count) & (_items.Length - 1)] = state;
            Count++;
        }

        /// <summary>Removes the state on top.</summary>
        /// <returns>The state.</returns>
        internal EditorState Pop() => TryPop(out var state) ? state : throw new InvalidOperationException(EmptyMessage);

        /// <summary>Removes the state on top.</summary>
        /// <param name="state">Receives the state.</param>
        /// <returns>Whether the stack held a state.</returns>
        internal bool TryPop([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out EditorState? state)
        {
            if (Count == 0)
            {
                state = null;
                return false;
            }

            var index = (_head + Count - 1) & (_items.Length - 1);
            state = _items[index]!;
            _items[index] = null;
            Count--;
            return true;
        }

        /// <summary>Gets the state on top.</summary>
        /// <returns>The state.</returns>
        internal EditorState Peek() => Count == 0 ? throw new InvalidOperationException(EmptyMessage) : _items[(_head + Count - 1) & (_items.Length - 1)]!;

        /// <summary>Replaces the state on top.</summary>
        /// <param name="state">The state.</param>
        internal void ReplaceTop(EditorState state)
        {
            if (Count == 0)
            {
                throw new InvalidOperationException(EmptyMessage);
            }

            _items[(_head + Count - 1) & (_items.Length - 1)] = state;
        }

        /// <summary>Drops the oldest states until a number of states is left.</summary>
        /// <param name="limit">The number of states to keep.</param>
        internal void TrimTo(int limit)
        {
            while (Count > limit)
            {
                _items[_head] = null;
                _head = (_head + 1) & (_items.Length - 1);
                Count--;
            }
        }

        /// <summary>Removes every state.</summary>
        internal void Clear()
        {
            Array.Clear(_items);
            _head = 0;
            Count = 0;
        }

        /// <summary>Doubles the ring and puts the oldest state first.</summary>
        private void Grow()
        {
            var items = new EditorState?[_items.Length * GrowthFactor];
            for (var index = 0; index < Count; index++)
            {
                items[index] = _items[(_head + index) & (_items.Length - 1)];
            }

            _items = items;
            _head = 0;
        }
    }
}
