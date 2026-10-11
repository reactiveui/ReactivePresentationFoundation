// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;

namespace RPF.Reactive.Generators;

/// <summary>The generated files, compared by content so that unchanged references do not regenerate.</summary>
/// <param name="files">The generated files.</param>
internal sealed class GeneratedSources(ImmutableArray<GeneratedFile> files) : IEquatable<GeneratedSources>
{
    /// <summary>Gets the generated files.</summary>
    internal ImmutableArray<GeneratedFile> Files { get; } = files;

    /// <inheritdoc/>
    public bool Equals(GeneratedSources? other)
    {
        if (other is null || other.Files.Length != Files.Length)
        {
            return false;
        }

        for (var index = 0; index < Files.Length; index++)
        {
            if (!Files[index].Equals(other.Files[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as GeneratedSources);

    /// <inheritdoc/>
    public override int GetHashCode() => Files.Length;
}
