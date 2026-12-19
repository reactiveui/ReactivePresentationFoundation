// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace RPF.Reactive.Generators;

/// <summary>
/// The metadata references of a compilation, equal to another set when it holds the same reference objects in the same order, so that an
/// edit of the project's own source, which keeps the references, does not run the generator again.
/// </summary>
/// <param name="references">The references.</param>
internal sealed class ReferenceSet(ImmutableArray<MetadataReference> references) : IEquatable<ReferenceSet>
{
    /// <summary>Gets the references.</summary>
    internal ImmutableArray<MetadataReference> References { get; } = references;

    /// <inheritdoc/>
    public bool Equals(ReferenceSet? other)
    {
        if (other is null || other.References.Length != References.Length)
        {
            return false;
        }

        for (var index = 0; index < References.Length; index++)
        {
            if (!ReferenceEquals(References[index], other.References[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as ReferenceSet);

    /// <inheritdoc/>
    public override int GetHashCode() => References.Length;

    /// <summary>Reads the references of a compilation.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <returns>The reference set.</returns>
    internal static ReferenceSet From(Compilation compilation)
    {
        var builder = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (var reference in compilation.References)
        {
            builder.Add(reference);
        }

        return new(builder.ToImmutable());
    }
}
