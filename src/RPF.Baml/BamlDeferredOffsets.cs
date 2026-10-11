// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml;

/// <summary>Checks the value positions of hoisted deferred keys. It uses no reflection.</summary>
internal static class BamlDeferredOffsets
{
    /// <summary>Rejects overlapping, missing, and out-of-range serialized value positions.</summary>
    /// <param name="keys">The hoisted key table.</param>
    /// <param name="length">The length of the serialized value section.</param>
    /// <param name="validateUniqueKeys">Whether legacy parsing validates key uniqueness before consumer insertion.</param>
    /// <param name="allowIndependentOffsets">Whether each value position is validated independently.</param>
    internal static void Validate(List<BamlDocumentReader.DeferredKey> keys, long length, bool validateUniqueKeys = true, bool allowIndependentOffsets = false)
    {
        if (keys.Count == 0 && length != 0)
        {
            throw new InvalidDataException("BAML deferred values have no dictionary keys.");
        }

        var previous = -1;
        HashSet<object> uniqueKeys = [];
        foreach (var key in keys)
        {
            if (!IsValidOffset(key.Offset, previous, length, allowIndependentOffsets))
            {
                throw new InvalidDataException("BAML deferred value positions must describe ordered, bounded value trees.");
            }

            if (validateUniqueKeys && !uniqueKeys.Add(key.Key))
            {
                throw new InvalidDataException("BAML deferred content contains duplicate dictionary keys.");
            }

            previous = key.Offset;
        }
    }

    /// <summary>Checks a single serialized value position in key-table order.</summary>
    /// <param name="offset">The current value position.</param>
    /// <param name="previous">The preceding value position, or -1 for the first key.</param>
    /// <param name="length">The length of the serialized value section.</param>
    /// <param name="allowIndependentOffsets">Whether each value position is validated independently.</param>
    /// <returns>Whether the position is valid for the selected reader path.</returns>
    private static bool IsValidOffset(int offset, int previous, long length, bool allowIndependentOffsets) =>
        allowIndependentOffsets
            ? offset >= 0 && offset <= length
            : offset > previous && offset < length && (previous != -1 || offset == 0);
}
