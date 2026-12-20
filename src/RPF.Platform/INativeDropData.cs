// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>The data of a drag that comes from the operating system.</summary>
internal interface INativeDropData
{
    /// <summary>Gets the names of the data formats the drag holds, the best representation first.</summary>
    IReadOnlyList<string> Formats { get; }

    /// <summary>Reads the data in a format.</summary>
    /// <param name="format">The name of the data format.</param>
    /// <returns>The bytes, or null when the format is not available.</returns>
    byte[]? Read(string format);
}
