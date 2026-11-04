// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;

namespace System.Windows;

/// <summary>Rejects cyclic package dictionary sources without retaining completed source visits.</summary>
public partial class ResourceDictionary
{
    /// <summary>The immutable active source chain for the current execution flow.</summary>
    private static readonly AsyncLocal<SourceFrame?> ActiveSourceChain = new();

    /// <summary>Checks package identity before entering a source conversion.</summary>
    /// <param name="source">The resolved absolute pack URI.</param>
    /// <returns>The scope that restores the previous source chain.</returns>
    private static SourceChainLease EnterSourceChain(Uri source)
    {
        SourceFrame? previous = ActiveSourceChain.Value;
        for (SourceFrame? frame = previous; frame is not null; frame = frame.Parent)
        {
            if (PackUriHelper.ComparePackUri(frame.Source, source) == 0)
            {
                throw new InvalidOperationException("Resource dictionary sources contain a cycle.");
            }
        }

        return new(previous, source);
    }

    /// <summary>Restores ambient source state on success and all failure paths.</summary>
    private readonly struct SourceChainLease : IDisposable
    {
        /// <summary>The prior immutable source chain.</summary>
        private readonly SourceFrame? _previous;

        /// <summary>Initializes a new instance of the <see cref="SourceChainLease"/> struct.</summary>
        /// <param name="previous">The chain to restore when conversion finishes.</param>
        /// <param name="source">The source URI entering conversion.</param>
        internal SourceChainLease(SourceFrame? previous, Uri source)
        {
            _previous = previous;
            ActiveSourceChain.Value = new(source, previous);
        }

        /// <inheritdoc/>
        public void Dispose() => ActiveSourceChain.Value = _previous;
    }

    /// <summary>Represents one immutable source URI and the previously active conversion.</summary>
    /// <param name="source">The current source URI.</param>
    /// <param name="parent">The enclosing conversion, or null.</param>
    private sealed class SourceFrame(Uri source, SourceFrame? parent)
    {
        /// <summary>Gets the resolved URI being converted.</summary>
        internal Uri Source { get; } = source;

        /// <summary>Gets the previously active conversion.</summary>
        internal SourceFrame? Parent { get; } = parent;
    }
}
