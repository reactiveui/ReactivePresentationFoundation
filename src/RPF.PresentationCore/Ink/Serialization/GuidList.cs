// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/GuidTagList.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Maps GUIDs to the tags that an ink stream stores them as, and back.</summary>
internal sealed class GuidList
{
    /// <summary>Stores the GUIDs of the GUID table of the stream, in the order of their tags.</summary>
    private readonly List<Guid> _customGuids = [];

    /// <summary>Finds the tag of a reserved GUID.</summary>
    /// <param name="guid">The GUID to find.</param>
    /// <returns>The tag, or zero when the GUID is not reserved.</returns>
    internal static uint FindKnownTag(Guid guid)
    {
        for (var index = 0; index < KnownIdCache.OriginalISFIdTable.Length; ++index)
        {
            if (guid == KnownIdCache.OriginalISFIdTable[index])
            {
                return KnownIdCache.KnownGuidBaseIndex + (uint)index;
            }
        }

        return IsfTag.Unknown;
    }

    /// <summary>Gets the size of the persisted data of a reserved GUID.</summary>
    /// <param name="guid">The GUID.</param>
    /// <returns>The size, or zero when the GUID is not reserved or its data carries its own size.</returns>
    internal static uint GetDataSizeIfKnownGuid(Guid guid)
    {
        for (var index = 0; index < KnownIdCache.OriginalISFIdTable.Length; ++index)
        {
            if (guid == KnownIdCache.OriginalISFIdTable[index])
            {
                return KnownIdCache.OriginalISFIdPersistenceSize[index];
            }
        }

        return 0;
    }

    /// <summary>Adds a GUID that is not reserved to the GUID table, unless it is already there.</summary>
    /// <param name="guid">The GUID to add.</param>
    /// <returns>Whether the GUID was added.</returns>
    internal bool Add(Guid guid)
    {
        if (FindTag(guid, true) != IsfTag.Unknown)
        {
            return false;
        }

        _customGuids.Add(guid);
        return true;
    }

    /// <summary>Finds the tag of a GUID.</summary>
    /// <param name="guid">The GUID to find.</param>
    /// <param name="findInKnownListFirst">Whether the reserved GUIDs are searched before the GUID table.</param>
    /// <returns>The tag, or zero when the GUID is unknown.</returns>
    internal uint FindTag(Guid guid, bool findInKnownListFirst)
    {
        uint tag;
        if (findInKnownListFirst)
        {
            tag = FindKnownTag(guid);
            return tag == IsfTag.Unknown ? FindCustomTag(guid) : tag;
        }

        tag = FindCustomTag(guid);
        return tag == IsfTag.Unknown ? FindKnownTag(guid) : tag;
    }

    /// <summary>Finds the GUID of a tag.</summary>
    /// <param name="tag">The tag to find.</param>
    /// <returns>The GUID, or an empty GUID when the tag is unknown.</returns>
    internal Guid FindGuid(uint tag)
    {
        Guid guid;
        if (tag < KnownIdCache.CustomGuidBaseIndex)
        {
            guid = FindKnownGuid(tag);
            return guid != Guid.Empty ? guid : FindCustomGuid(tag);
        }

        guid = FindCustomGuid(tag);
        return guid != Guid.Empty ? guid : FindKnownGuid(tag);
    }

    /// <summary>Writes the GUID table.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <returns>The number of bytes that were written, which is zero when the table is empty.</returns>
    internal uint Save(Stream stream)
    {
        var size = (uint)(_customGuids.Count * IsfNative.SizeOfGuid);
        if (size == 0)
        {
            return 0;
        }

        var written = SerializationHelper.Encode(stream, IsfTag.GuidTable);
        written += SerializationHelper.Encode(stream, size);
        Span<byte> bytes = stackalloc byte[(int)IsfNative.SizeOfGuid];
        foreach (var guid in _customGuids)
        {
            _ = guid.TryWriteBytes(bytes);
            stream.Write(bytes);
        }

        return written + size;
    }

    /// <summary>Reads the GUID table.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="size">The size of the table in bytes.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal uint Load(Stream stream, uint size)
    {
        uint bytesLoaded = 0;
        _customGuids.Clear();
        var count = size / IsfNative.SizeOfGuid;
        var guids = new byte[IsfNative.SizeOfGuid];
        for (uint index = 0; index < count; index++)
        {
            var bytesRead = StrokeCollectionSerializer.ReliableRead(stream, guids, IsfNative.SizeOfGuid);
            bytesLoaded += bytesRead;
            if (bytesRead != IsfNative.SizeOfGuid)
            {
                break;
            }

            _customGuids.Add(new(guids));
        }

        return bytesLoaded;
    }

    /// <summary>Finds the GUID of a tag that stands for a reserved GUID.</summary>
    /// <param name="tag">The tag to find.</param>
    /// <returns>The GUID, or an empty GUID when the tag is not assigned.</returns>
    private static Guid FindKnownGuid(uint tag)
    {
        if (tag < KnownIdCache.KnownGuidBaseIndex)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var index = tag - KnownIdCache.KnownGuidBaseIndex;
        return index >= KnownIdCache.OriginalISFIdTable.Length ? Guid.Empty : KnownIdCache.OriginalISFIdTable[(int)index];
    }

    /// <summary>Finds the tag of a GUID of the GUID table.</summary>
    /// <param name="guid">The GUID to find.</param>
    /// <returns>The tag, or zero when the GUID is not in the table.</returns>
    private uint FindCustomTag(Guid guid)
    {
        var index = _customGuids.IndexOf(guid);
        return index < 0 ? IsfTag.Unknown : KnownIdCache.CustomGuidBaseIndex + (uint)index;
    }

    /// <summary>Finds the GUID of a tag that stands for a GUID of the GUID table.</summary>
    /// <param name="tag">The tag to find.</param>
    /// <returns>The GUID, or an empty GUID when the tag is not assigned.</returns>
    private Guid FindCustomGuid(uint tag)
    {
        if (tag < KnownIdCache.CustomGuidBaseIndex)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var index = tag - KnownIdCache.CustomGuidBaseIndex;
        return index >= _customGuids.Count ? Guid.Empty : _customGuids[(int)index];
    }
}

#nullable restore annotations
