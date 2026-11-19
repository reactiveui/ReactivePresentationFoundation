// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;

namespace RPF.Reactive.Generators;

/// <summary>One generated source file.</summary>
/// <param name="hintName">The hint name of the file.</param>
/// <param name="text">The source text.</param>
internal sealed class GeneratedFile(string hintName, string text) : IEquatable<GeneratedFile>
{
    /// <summary>Gets the hint name of the file.</summary>
    internal string HintName { get; } = hintName;

    /// <summary>Gets the source text.</summary>
    internal string Text { get; } = text;

    /// <inheritdoc/>
    public bool Equals(GeneratedFile? other) => other is not null && string.Equals(HintName, other.HintName, StringComparison.Ordinal) && string.Equals(Text, other.Text, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as GeneratedFile);

    /// <inheritdoc/>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(HintName);
}
