// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

/// <summary>Represents continuation state at a line break.</summary>
/// <remarks>The current implementation represents a line break with neither a formatter record nor a modifier scope.</remarks>
public sealed class TextLineBreak : IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="TextLineBreak"/> class without formatter state.</summary>
    internal TextLineBreak()
    {
    }

    /// <summary>Finalizes an instance of the <see cref="TextLineBreak"/> class.</summary>
    [SuppressMessage("Performance", "PSH1002", Justification = "Preserves the WPF finalizer signature. Record-free breaks have no state to release.")]
    ~TextLineBreak()
    {
    }

    /// <summary>Creates a distinct line break with the same continuation state.</summary>
    /// <returns>The cloned line break.</returns>
    public TextLineBreak Clone() => new();

    /// <summary>Releases resources associated with the continuation state.</summary>
    public void Dispose() => GC.SuppressFinalize(this);
}
