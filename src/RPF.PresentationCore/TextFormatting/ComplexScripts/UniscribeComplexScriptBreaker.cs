// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static System.Windows.Media.TextFormatting.UniscribeComplexScriptBreaker.NativeMethods;

namespace System.Windows.Media.TextFormatting;

/// <summary>Finds the line breaks of Thai, Lao, Khmer and Myanmar text with Uniscribe: <c>ScriptItemize</c> splits the run into items and <c>ScriptBreak</c> marks the soft breaks.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe partial class UniscribeComplexScriptBreaker : IComplexScriptBreaker
{
    /// <summary>The bit of <c>SCRIPT_LOGATTR</c> that marks a soft break (<c>fSoftBreak</c>), a place where a line may break.</summary>
    private const byte SoftBreak = 1;

    /// <summary>The smallest number of items <c>ScriptItemize</c> accepts.</summary>
    private const int MinimumItems = 2;

    /// <summary>The distance in bytes from the start of a script item to its analysis, which follows the character position.</summary>
    private const int AnalysisOffset = sizeof(int);

    /// <summary>The value that stands for a successful <c>HRESULT</c>.</summary>
    private const int Success = 0;

    /// <summary>Gets the only instance.</summary>
    internal static UniscribeComplexScriptBreaker Instance { get; } = new();

    /// <inheritdoc/>
    public bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries)
    {
        if (text.IsEmpty)
        {
            return true;
        }

        var items = ArrayPool<ScriptItem>.Shared.Rent(Math.Max(text.Length, MinimumItems) + 1);
        var attributes = ArrayPool<byte>.Shared.Rent(text.Length);
        try
        {
            return Break(text, items, attributes, boundaries);
        }
        finally
        {
            ArrayPool<ScriptItem>.Shared.Return(items);
            ArrayPool<byte>.Shared.Return(attributes);
        }
    }

    /// <summary>Splits the text into items and marks the soft breaks of each.</summary>
    /// <param name="text">The text.</param>
    /// <param name="items">The buffer for the items, one more than the characters of the text.</param>
    /// <param name="attributes">The buffer for the logical attributes, one for each character.</param>
    /// <param name="boundaries">Receives the offsets of the soft breaks.</param>
    /// <returns>Whether Uniscribe analyzed the text.</returns>
    private static bool Break(ReadOnlySpan<char> text, ScriptItem[] items, byte[] attributes, List<int> boundaries)
    {
        fixed (char* characters = text)
        fixed (ScriptItem* itemBuffer = items)
        fixed (byte* attributeBuffer = attributes)
        {
            var count = 0;
            if (ScriptItemize(characters, text.Length, Math.Max(text.Length, MinimumItems), null, null, itemBuffer, &count) != Success || count <= 0)
            {
                return false;
            }

            for (var index = 0; index < count; index++)
            {
                var start = itemBuffer[index].CharacterPosition;
                var length = itemBuffer[index + 1].CharacterPosition - start;
                if (ScriptBreak(characters + start, length, (ScriptAnalysis*)((byte*)(itemBuffer + index) + AnalysisOffset), attributeBuffer) != Success)
                {
                    return false;
                }

                for (var offset = 1; offset < length; offset++)
                {
                    if ((attributeBuffer[offset] & SoftBreak) != 0)
                    {
                        boundaries.Add(start + offset);
                    }
                }
            }

            return true;
        }
    }

    /// <summary>The functions of Uniscribe that the breaker calls.</summary>
    internal static partial class NativeMethods
    {
        /// <summary>Splits a text into script items (<c>ScriptItemize</c>).</summary>
        /// <param name="characters">The characters.</param>
        /// <param name="length">The number of characters.</param>
        /// <param name="maximumItems">The size of the item buffer, in items.</param>
        /// <param name="control">The control structure, or null.</param>
        /// <param name="state">The state structure, or null.</param>
        /// <param name="items">Receives the items, one more than the number found.</param>
        /// <param name="itemCount">Receives the number of items.</param>
        /// <returns>An <c>HRESULT</c>.</returns>
        [LibraryImport("usp10.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int ScriptItemize(char* characters, int length, int maximumItems, void* control, void* state, ScriptItem* items, int* itemCount);

        /// <summary>Marks the places of an item where a line may break (<c>ScriptBreak</c>).</summary>
        /// <param name="characters">The characters of the item.</param>
        /// <param name="length">The number of characters.</param>
        /// <param name="analysis">The analysis of the item.</param>
        /// <param name="attributes">Receives the logical attributes, one for each character.</param>
        /// <returns>An <c>HRESULT</c>.</returns>
        [LibraryImport("usp10.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int ScriptBreak(char* characters, int length, ScriptAnalysis* analysis, byte* attributes);

        /// <summary>The native <c>SCRIPT_ANALYSIS</c> structure: the script and the flags in one word and the state in another.</summary>
        /// <param name="Flags">The script identifier and the direction flags.</param>
        /// <param name="State">The <c>SCRIPT_STATE</c> bit field.</param>
        [StructLayout(LayoutKind.Sequential)]
        internal readonly record struct ScriptAnalysis(ushort Flags, ushort State);

        /// <summary>The native <c>SCRIPT_ITEM</c> structure.</summary>
        /// <param name="CharacterPosition">The index of the first character of the item.</param>
        /// <param name="Analysis">The analysis of the item.</param>
        [StructLayout(LayoutKind.Sequential)]
        internal readonly record struct ScriptItem(int CharacterPosition, ScriptAnalysis Analysis);
    }
}
