// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

/// <summary>Provides the canonical visual collection enumerator.</summary>
public sealed partial class VisualCollection
{
    /// <summary>Enumerates visual identities and empty slots in collection order.</summary>
    [SuppressMessage("Performance", "PSH1005", Justification = "The pinned WPF v10.0.13 VisualCollection.Enumerator declares no equality members or interfaces.")]
    public struct Enumerator : IEnumerator
    {
        /// <summary>The position after the final slot.</summary>
        private const int AfterLast = -2;

        /// <summary>The enumerated collection.</summary>
        private readonly VisualCollection _collection;

        /// <summary>The collection revision captured when enumeration began.</summary>
        private readonly uint _version;

        /// <summary>The slot index, or minus one before starting and minus two after finishing.</summary>
        private int _index;

        /// <summary>The last yielded visual or empty slot.</summary>
        private Visual? _current;

        /// <summary>Initializes a new instance of the <see cref="Enumerator"/> struct.</summary>
        /// <param name="collection">The collection to enumerate.</param>
        internal Enumerator(VisualCollection collection)
        {
            _collection = collection;
            _version = collection._version;
            _index = -1;
            _current = null;
        }

        /// <summary>Gets the current visual or empty slot.</summary>
#nullable disable annotations
        [SuppressMessage("Style", "SST1460", Justification = "The pinned WPF v10.0.13 enumerator getter does not carry readonly accessor metadata.")]
        public Visual Current
#nullable restore annotations
        {
            get
            {
                if (_index < 0)
                {
                    throw new InvalidOperationException("The enumerator is not positioned on an entry.");
                }

                return _current!;
            }
        }

        /// <inheritdoc/>
        [SuppressMessage("Style", "SST1460", Justification = "The pinned WPF v10.0.13 explicit enumerator getter does not carry readonly accessor metadata.")]
        object IEnumerator.Current => Current;

        /// <summary>Advances to the next slot.</summary>
        /// <returns>Whether a slot is available.</returns>
        public bool MoveNext()
        {
            VerifyVersion();
            if (_index > AfterLast && _index < _collection._items.Count - 1)
            {
                _index++;
                _current = _collection._items[_index];
                return true;
            }

            _current = null;
            _index = AfterLast;
            return false;
        }

        /// <summary>Returns the enumerator to its initial position.</summary>
        public void Reset()
        {
            VerifyVersion();
            _index = -1;
        }

        /// <summary>Checks dispatcher affinity and the captured revision.</summary>
        private readonly void VerifyVersion()
        {
            _collection._owner.VerifyAccess();
            if (_version == _collection._version)
            {
                return;
            }

            throw new InvalidOperationException("The visual collection changed during enumeration.");
        }
    }
}
