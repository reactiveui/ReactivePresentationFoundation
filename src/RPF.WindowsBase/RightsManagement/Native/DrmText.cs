// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace MS.Internal.Security.RightsManagement;

/// <summary>Converts the null-terminated UTF-16 buffers of the AD RMS client to strings.</summary>
internal static class DrmText
{
    /// <summary>Converts a buffer that the client filled to a string that ends at the first null character.</summary>
    /// <param name="buffer">The buffer, or <see langword="null"/> when the client reported length zero.</param>
    /// <returns>The text, or <see langword="null"/> for no buffer.</returns>
    internal static string? FromBufferOrNull(char[]? buffer) => buffer is null ? null : FromBuffer(buffer);

    /// <summary>Converts a buffer that the client filled to a string that ends at the first null character.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <returns>The text.</returns>
    internal static string FromBuffer(char[] buffer)
    {
        var end = Array.IndexOf(buffer, '\0');
        return new(buffer, 0, end < 0 ? buffer.Length : end);
    }

    /// <summary>Allocates a buffer for a length that the client reported, or none for length zero.</summary>
    /// <param name="length">The length in characters.</param>
    /// <returns>The buffer, or <see langword="null"/> for length zero.</returns>
    internal static char[]? Allocate(uint length) => length != 0 ? new char[checked((int)length)] : null;
}
