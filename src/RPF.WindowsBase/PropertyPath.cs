// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes a sequence of CLR properties.</summary>
public sealed class PropertyPath
{
    /// <summary>Initializes a new instance of the <see cref="PropertyPath"/> class.</summary>
    /// <param name="path">The dot-separated property path.</param>
    public PropertyPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        Path = path;
    }

    /// <summary>Gets the dot-separated property path.</summary>
    public string Path { get; }
}
