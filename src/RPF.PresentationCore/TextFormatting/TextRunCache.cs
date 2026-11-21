// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Manages cached text runs supplied to a text formatter.</summary>
/// <remarks>
/// The portable formatter caches every fetched run (characters, terminators, modifiers, hidden and
/// embedded runs) for line formatting, and line or paragraph terminators for paragraph measurement.
/// Adjacent runs sharing the same instance coalesce into one span; formatting from inside a retained
/// span uses its remaining length. Runs whose end source index exceeds <see cref="int.MaxValue"/> are unsupported.
/// </remarks>
public sealed class TextRunCache
{
    /// <summary>Gets or sets the formatter-owned cache implementation.</summary>
    internal ITextRunCacheStorage? Storage { get; set; }

    /// <summary>Notifies the cache that a range of text has changed.</summary>
    /// <param name="textSourceCharacterIndex">The index where the change begins.</param>
    /// <param name="addition">The number of characters added.</param>
    /// <param name="removal">The number of characters removed.</param>
    public void Change(int textSourceCharacterIndex, int addition, int removal) => Storage?.Change(textSourceCharacterIndex, addition, removal);

    /// <summary>Clears the cached text runs.</summary>
    public void Invalidate() => Storage = null;
}
