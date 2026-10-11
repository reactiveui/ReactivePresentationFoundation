// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media;

/// <summary>Locates a selected OpenType face within the complete collection.</summary>
internal sealed partial class OpenTypeFontMetrics
{
    /// <summary>The TrueType Collection signature.</summary>
    private const uint CollectionSignature = 0x74746366;

    /// <summary>The first supported collection header version.</summary>
    private const uint CollectionVersion1 = 0x00010000;

    /// <summary>The collection header version with a digital-signature descriptor.</summary>
    private const uint CollectionVersion2 = 0x00020000;

    /// <summary>The fixed size of the collection header prefix.</summary>
    private const int CollectionPrefixSize = 12;

    /// <summary>The size of the version-two digital-signature descriptor.</summary>
    private const int SignatureDescriptorSize = 12;

    /// <summary>The Apple TrueType SFNT signature.</summary>
    private const uint AppleTrueTypeSignature = 0x74727565;

    /// <summary>The CFF version 2 table tag.</summary>
    private const uint Cff2TableTag = 0x43464632;

    /// <summary>The tag of a present collection digital-signature table.</summary>
    private const uint DigitalSignatureTag = 0x44534947;

    /// <summary>The OpenType SFNT signature for CFF outlines.</summary>
    private const uint OpenTypeCffSignature = 0x4F54544F;

    /// <summary>The CFF version 1 table tag, including its trailing space.</summary>
    private const uint CffTableTag = 0x43464620;

    /// <summary>Locates a standalone face or a selected collection face.</summary>
    /// <param name="data">The complete font bytes.</param>
    /// <param name="faceIndex">The requested zero-based face index.</param>
    /// <returns>The byte offset of the selected SFNT directory.</returns>
    internal static int GetFaceDirectoryOffset(ReadOnlySpan<byte> data, uint faceIndex)
    {
        Require(data.Length >= SfntHeaderSize);
        var signature = U32(data, 0);
        if (signature != CollectionSignature)
        {
            if (signature is TrueTypeSignature or AppleTrueTypeSignature or OpenTypeCffSignature)
            {
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(faceIndex, 1U);
            }

            return 0;
        }

        var headerEnd = ReadCollectionHeader(data, out var faceCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(faceIndex, faceCount);
        var offset = U32(data, CollectionPrefixSize + (DWordSize * (int)faceIndex));

        // Real collections (for example wqy-zenhei.ttc) place tables off four-byte boundaries; every shipping rasterizer loads them.
        Require(offset >= headerEnd && offset <= data.Length - SfntHeaderSize);
        var faceSignature = U32(data, (int)offset);
        Require(IsSupportedFaceSignature(data, faceSignature, (int)offset));

        return (int)offset;
    }

    /// <summary>Bounds the face-offset array and validates the version-two signature descriptor.</summary>
    /// <param name="data">The complete collection bytes.</param>
    /// <param name="faceCount">The number of face offsets in the collection.</param>
    /// <returns>The first byte after the collection header.</returns>
    internal static int ReadCollectionHeader(ReadOnlySpan<byte> data, out uint faceCount)
    {
        Require(data.Length >= CollectionPrefixSize && U32(data, 0) == CollectionSignature);
        var version = U32(data, DWordSize);
        Require(version is CollectionVersion1 or CollectionVersion2);
        var fixedSize = version == CollectionVersion2 ? CollectionPrefixSize + SignatureDescriptorSize : CollectionPrefixSize;
        faceCount = U32(data, TwoDWordSize);
        Require(data.Length >= fixedSize && faceCount != 0 && faceCount <= (data.Length - fixedSize) / DWordSize);
        var offsetsLength = DWordSize * (int)faceCount;
        var headerEnd = fixedSize + offsetsLength;
        if (version == CollectionVersion2)
        {
            ValidateSignatureDescriptor(data, CollectionPrefixSize + offsetsLength, headerEnd);
        }

        return headerEnd;
    }

    /// <summary>Checks table bounds against the font bytes and the selected directory.</summary>
    /// <param name="offset">The absolute table offset from the start of the font bytes.</param>
    /// <param name="length">The table length.</param>
    /// <param name="minimumOffset">The first byte after the font or collection header.</param>
    /// <param name="directoryStart">The first byte of the selected SFNT directory.</param>
    /// <param name="directoryEnd">The first byte after the selected SFNT directory.</param>
    /// <param name="dataLength">The complete font length.</param>
    /// <returns>Whether the table has a bounded, aligned range.</returns>
    internal static bool IsTableRangeValid(uint offset, uint length, int minimumOffset, int directoryStart, int directoryEnd, int dataLength) =>
        offset >= minimumOffset && offset <= dataLength && length <= dataLength - offset &&
        (offset >= directoryEnd || offset + length <= directoryStart);

    /// <summary>Checks that a collection face starts with a TrueType, Apple TrueType or OpenType signature and that an OpenType face has a CFF or CFF2 table.</summary>
    /// <param name="data">The complete collection bytes.</param>
    /// <param name="signature">The face signature.</param>
    /// <param name="offset">The face directory offset.</param>
    /// <returns>Whether the face can be read.</returns>
    private static bool IsSupportedFaceSignature(ReadOnlySpan<byte> data, uint signature, int offset) =>
        signature is TrueTypeSignature or AppleTrueTypeSignature ||
        (signature == OpenTypeCffSignature && (FindTableRange(data, offset, CffTableTag) is not null || FindTableRange(data, offset, Cff2TableTag) is not null));

    /// <summary>Validates the optional digital-signature range without interpreting its contents.</summary>
    /// <param name="data">The complete collection bytes.</param>
    /// <param name="descriptorOffset">The byte offset of the descriptor fields.</param>
    /// <param name="headerEnd">The first byte following the collection header.</param>
    private static void ValidateSignatureDescriptor(ReadOnlySpan<byte> data, int descriptorOffset, int headerEnd)
    {
        var tag = U32(data, descriptorOffset);
        var length = U32(data, descriptorOffset + DWordSize);
        var offset = U32(data, descriptorOffset + TwoDWordSize);
        if (tag == 0 && length == 0 && offset == 0)
        {
            return;
        }

        Require(tag == DigitalSignatureTag && length != 0 && offset >= headerEnd &&
            offset <= data.Length && length <= data.Length - offset);
    }
}
