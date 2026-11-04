// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;

namespace System.Windows;

/// <summary>Rejects cyclic dictionary sources without retaining completed source visits.</summary>
public partial class ResourceDictionary
{
    /// <summary>The synchronous parser's active chain, excluded from independently scheduled execution contexts.</summary>
    [ThreadStatic]
    private static SourceFrame? _activeSourceChain;

    /// <summary>Checks resource identity before entering a source conversion.</summary>
    /// <param name="source">The resolved absolute source URI.</param>
    /// <returns>The scope that restores the previous source chain.</returns>
    private static SourceChainLease EnterSourceChain(Uri source)
    {
        SourceFrame? previous = _activeSourceChain;
        for (SourceFrame? frame = previous; frame is not null; frame = frame.Parent)
        {
            if (IsSameSource(frame.Source, source))
            {
                throw new InvalidOperationException("Resource dictionary sources contain a cycle.");
            }
        }

        return new(previous, source);
    }

    /// <summary>Compares the underlying file or package part independently of query and fragment.</summary>
    /// <param name="left">The active resource URI.</param>
    /// <param name="right">The requested resource URI.</param>
    /// <returns>Whether both URIs address the same resource.</returns>
    private static bool IsSameSource(Uri left, Uri right)
    {
        if (left.IsFile && right.IsFile)
        {
            return string.Equals(
                Path.GetFullPath(left.LocalPath),
                Path.GetFullPath(right.LocalPath),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        }

        return left.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase) &&
            right.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase)
            ? PackUriHelper.ComparePackUri(left, right) == 0
            : left.Equals(right);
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
            _activeSourceChain = new(source, previous);
        }

        /// <inheritdoc/>
        public void Dispose() => _activeSourceChain = _previous;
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
