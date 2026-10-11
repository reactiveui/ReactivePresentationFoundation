// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Traverses live text positions without descending into embedded visual trees.</summary>
public partial class TextBlock
{
    /// <summary>Retains WPF's live pointer traversal and enumerator lifecycle.</summary>
    /// <param name="start">The existing complex content start, when available.</param>
    private sealed class InlineHostedElements(TextPointer? start) : IEnumerator<IInputElement>
    {
        /// <summary>The retained start boundary until disposal.</summary>
        private TextPointer? _start = start;

        /// <summary>The live position, initialized on the first move.</summary>
        private TextPointer? _position;

        /// <summary>Records disposal independently of empty content.</summary>
        private bool _disposed;

        /// <summary>Retains the completed traversal state across subsequent moves.</summary>
        private bool _finished;

        /// <inheritdoc/>
        public IInputElement Current
        {
            get
            {
                if (_disposed || _position is null)
                {
                    throw new InvalidOperationException("The hosted element enumerator has no current element.");
                }

                return (_position.GetAdjacentElement(LogicalDirection.Forward) as IInputElement)!;
            }
        }

        /// <inheritdoc/>
        object IEnumerator.Current => Current;

        /// <inheritdoc/>
        public bool MoveNext()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_start is null || _finished)
            {
                return false;
            }

            _position = _position?.GetNextContextPosition(LogicalDirection.Forward) ?? _start;
            while (_position?.CompareTo(_position.DocumentEnd) < 0)
            {
                if (_position.GetPointerContext(LogicalDirection.Forward) is TextPointerContext.ElementStart or TextPointerContext.EmbeddedElement)
                {
                    return true;
                }

                _position = _position.GetNextContextPosition(LogicalDirection.Forward);
            }

            _finished = true;
            return false;
        }

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "RCS1079", Justification = "WPF HostedElements.IEnumerator.Reset throws NotImplementedException.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST2485", Justification = "WPF HostedElements.IEnumerator.Reset throws NotImplementedException.")]
        public void Reset() => throw new NotImplementedException();

        /// <inheritdoc/>
        public void Dispose()
        {
            _disposed = true;
            _position = null;
            _start = null;
        }
    }
}
