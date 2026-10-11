// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

/// <summary>Represents continuation state at a line break.</summary>
/// <remarks>A line break carries the modifier scopes that are still open where the line ends; a line with no open scope has no line break.</remarks>
public sealed class TextLineBreak : IDisposable
{
    /// <summary>The modifier scopes that continue onto the next line, outermost first.</summary>
    private readonly TextModifier[] _scopes;

    /// <summary>Initializes a new instance of the <see cref="TextLineBreak"/> class without formatter state.</summary>
    internal TextLineBreak() => _scopes = [];

    /// <summary>Initializes a new instance of the <see cref="TextLineBreak"/> class with open modifier scopes.</summary>
    /// <param name="scopes">The modifier scopes that continue onto the next line, outermost first.</param>
    internal TextLineBreak(TextModifier[] scopes) => _scopes = scopes;

    /// <summary>Finalizes an instance of the <see cref="TextLineBreak"/> class.</summary>
    [SuppressMessage("Performance", "PSH1002", Justification = "Preserves the WPF finalizer signature. Record-free breaks have no state to release.")]
    ~TextLineBreak()
    {
    }

    /// <summary>Gets the modifier scopes that continue onto the next line, outermost first.</summary>
    internal IReadOnlyList<TextModifier> Scopes => _scopes;

    /// <summary>Creates a distinct line break with the same continuation state.</summary>
    /// <returns>The cloned line break.</returns>
    public TextLineBreak Clone() => new([.. _scopes]);

    /// <summary>Releases resources associated with the continuation state.</summary>
    public void Dispose() => GC.SuppressFinalize(this);
}
