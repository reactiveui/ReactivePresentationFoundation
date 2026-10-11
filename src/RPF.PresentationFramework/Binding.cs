// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Provides binding behavior.</summary>
/// <param name = "path">The path value.</param>
public sealed class Binding(string path)
{
    /// <summary>Gets the path.</summary>
    public string Path { get; } = path;

    /// <summary>Gets or sets the relative source.</summary>
    public RelativeSource? RelativeSource { get; set; }

    /// <summary>Gets or sets the source.</summary>
    public object? Source { get; set; }
}
