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

    /// <summary>Writes data in a format into the data object of the drag, as a target does when it reports what it did with the data (the performed drop effect of an optimized move).</summary>
    /// <param name="format">The name of the data format.</param>
    /// <param name="data">The bytes, in the encoding that <see cref="Read"/> returns for the format.</param>
    /// <returns><see langword="true"/> when the source took the data; the default has no write path to the source.</returns>
    bool SetData(string format, byte[] data) => false;
}
