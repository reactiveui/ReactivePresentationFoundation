// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using RPF.Presentation.Native;

namespace System.Windows.Media;

/// <summary>Maps local DirectWrite faces to file locations and OpenType named instances.</summary>
internal static unsafe partial class DirectWriteFonts
{
    /// <summary>Slot of <c>CreateFontFace</c> in the DirectWrite interface.</summary>
    private const int CreateFontFaceSlot = 13;

    /// <summary>Slot of IDWriteFontFamily1.GetFontFaceReference.</summary>
    private const int GetReferenceSlot = 11;

    /// <summary>Slot of IDWriteFontFaceReference.GetFontFile.</summary>
    private const int GetFileSlot = 8;

    /// <summary>Slot of IDWriteFontFaceReference.GetFontFaceIndex.</summary>
    private const int GetIndexSlot = 6;

    /// <summary>Slot of IDWriteFactory6.CreateFontResource.</summary>
    private const int ResourceSlot = 49;

    /// <summary>Slot of IDWriteFontResource.HasVariations.</summary>
    private const int VariationsSlot = 12;

    /// <summary>Slot of <c>GetReferenceKey</c> in the DirectWrite interface.</summary>
    private const int GetReferenceKeySlot = 3;

    /// <summary>Slot of <c>GetLoader</c> in the DirectWrite interface.</summary>
    private const int GetLoaderSlot = 4;

    /// <summary>Slot of <c>GetFilePathLengthFromKey</c> in the DirectWrite interface.</summary>
    private const int GetFilePathLengthFromKeySlot = 4;

    /// <summary>Slot of <c>GetFilePathFromKey</c> in the DirectWrite interface.</summary>
    private const int GetFilePathFromKeySlot = 5;

    /// <summary>Slot of <c>TryGetFontTable</c> in the DirectWrite interface.</summary>
    private const int TryGetFontTableSlot = 12;

    /// <summary>Slot of <c>ReleaseFontTable</c> in the DirectWrite interface.</summary>
    private const int ReleaseFontTableSlot = 13;

    /// <summary>Slot of <c>GetFontAxisValueCount</c> in the DirectWrite interface.</summary>
    private const int GetFontAxisValueCountSlot = 53;

    /// <summary>Slot of <c>GetFontAxisValues</c> in the DirectWrite interface.</summary>
    private const int GetFontAxisValuesSlot = 54;

    /// <summary>The little-endian DirectWrite table tag for fvar.</summary>
    private const uint VariationTag = 0x72617666;

    /// <summary>Bits reserved for the font collection index below the one-based instance number.</summary>
    private const int InstanceShift = 16;

    /// <summary>Stack capacity for typical local paths.</summary>
    private const int PathCapacity = 512;

    /// <summary>Stack capacity for common OpenType variation axes.</summary>
    private const int AxisCapacity = 16;

    /// <summary>Obtains the local path and face index without retaining the native face or file.</summary>
    /// <param name="factory">The DirectWrite 6 factory.</param>
    /// <param name="family">The extended family interface.</param>
    /// <param name="position">The face ordinal.</param>
    /// <param name="font">The physical font.</param>
    /// <param name="path">The local font file.</param>
    /// <param name="index">The collection and instance index.</param>
    /// <returns>Whether a single local file is available.</returns>
    private static bool TryGetSource(nint factory, nint family, int position, nint font, out string path, out uint index)
    {
        using var reference = At(family, GetReferenceSlot, position);
        using var file = Get(reference.Pointer, GetFileSlot);
        index = (uint)Value(reference.Pointer, GetIndexSlot);
        path = LocalPath(file.Pointer);
        if (path.Length == 0)
        {
            return false;
        }

        nint resource = 0;
        var create = (delegate* unmanaged[MemberFunction]<nint, nint, uint, nint*, int>)WicCom.Method(factory, ResourceSlot);
        if (create(factory, file.Pointer, index, &resource) >= 0)
        {
            using var owner = new Reference(resource);
            if (Value(resource, VariationsSlot) != 0)
            {
                using var face = Get(font, CreateFontFaceSlot);
                index |= InstanceIndex(face.Pointer);
            }
        }

        return true;
    }

    /// <summary>Resolves the file key while both the file and its loader are alive.</summary>
    /// <param name="file">The font file.</param>
    /// <returns>The path, or the empty string for a nonlocal source.</returns>
    private static string LocalPath(nint file)
    {
        using var loader = Get(file, GetLoaderSlot);
        var id = new Guid("b2d9f3ec-c9fe-4a11-a2ec-d86208f7c0a2");
        if (Marshal.QueryInterface(loader.Pointer, in id, out var local) < 0)
        {
            return string.Empty;
        }

        using var localOwner = new Reference(local);
        var keySize = 0;
        nint key = 0;
        var getKey = (delegate* unmanaged[MemberFunction]<nint, nint*, int*, int>)WicCom.Method(file, GetReferenceKeySlot);
        Marshal.ThrowExceptionForHR(getKey(file, &key, &keySize));
        var length = 0;
        var getLength = (delegate* unmanaged[MemberFunction]<nint, nint, int, int*, int>)WicCom.Method(local, GetFilePathLengthFromKeySlot);
        Marshal.ThrowExceptionForHR(getLength(local, key, keySize, &length));
        var size = checked(length + 1);
        Span<char> buffer = size <= PathCapacity ? stackalloc char[PathCapacity] : new char[size];
        fixed (char* destination = buffer)
        {
            var getPath = (delegate* unmanaged[MemberFunction]<nint, nint, int, char*, int, int>)WicCom.Method(local, GetFilePathFromKeySlot);
            Marshal.ThrowExceptionForHR(getPath(local, key, keySize, destination, size));
        }

        return new(buffer[..length]);
    }

    /// <summary>Maps design coordinates to the same named instance index as the managed file reader.</summary>
    /// <param name="face">The physical font face.</param>
    /// <returns>The encoded instance, or zero for a static or default face.</returns>
    private static uint InstanceIndex(nint face)
    {
        var getTable = (delegate* unmanaged[MemberFunction]<nint, uint, byte**, int*, nint*, out int, int>)WicCom.Method(face, TryGetFontTableSlot);
        byte* data = null;
        nint context = 0;
        var size = 0;
        if (getTable(face, VariationTag, &data, &size, &context, out var exists) < 0 || exists == 0)
        {
            return 0;
        }

        try
        {
            var id = new Guid("98eff3a5-b667-479a-b145-e2fa5b9fdc29");
            if (Marshal.QueryInterface(face, in id, out var variable) < 0)
            {
                return 0;
            }

            using var owner = new Reference(variable);
            var variations = OpenTypeFontVariations.TryRead(new(data, size), default);
            return variations is null ? 0 : FindInstance(variable, variations);
        }
        finally
        {
            ((delegate* unmanaged[MemberFunction]<nint, nint, void>)WicCom.Method(face, ReleaseFontTableSlot))(face, context);
        }
    }

    /// <summary>Matches all axes by tag because DirectWrite may append standard axes or reorder them.</summary>
    /// <param name="face">The IDWriteFontFace5 interface.</param>
    /// <param name="variations">The named coordinates from the file.</param>
    /// <returns>The packed instance number.</returns>
    private static uint FindInstance(nint face, OpenTypeFontVariations variations)
    {
        var count = Value(face, GetFontAxisValueCountSlot);
        Span<AxisValue> axes = count <= AxisCapacity ? stackalloc AxisValue[count] : new AxisValue[count];
        fixed (AxisValue* values = axes)
        {
            var getAxes = (delegate* unmanaged[MemberFunction]<nint, AxisValue*, int, int>)WicCom.Method(face, GetFontAxisValuesSlot);
            Marshal.ThrowExceptionForHR(getAxes(face, values, count));
        }

        for (var i = 0; i < variations.Instances.Length; i++)
        {
            var coordinates = variations.Instances[i].Coordinates;
            if (Matches(axes, variations.Axes, coordinates))
            {
                return variations.IsDefault(coordinates) ? 0 : (uint)(i + 1) << InstanceShift;
            }
        }

        return 0;
    }

    /// <summary>Compares coordinates at the single precision supplied by DirectWrite.</summary>
    /// <param name="values">Native axis values.</param>
    /// <param name="axes">The font axis order.</param>
    /// <param name="coordinates">The coordinates of a named instance.</param>
    /// <returns>Whether every design coordinate matches.</returns>
    private static bool Matches(ReadOnlySpan<AxisValue> values, OpenTypeFontVariations.Axis[] axes, double[] coordinates)
    {
        for (var i = 0; i < axes.Length; i++)
        {
            var tag = BinaryPrimitives.ReverseEndianness(axes[i].Tag);
            var j = 0;
            while (j < values.Length && values[j].Tag != tag)
            {
                j++;
            }

            if (j == values.Length || Math.Abs(values[j].Value - (float)coordinates[i]) > float.Epsilon)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>A DWRITE_FONT_AXIS_VALUE returned by the native font face.</summary>
    /// <param name="Tag">The little-endian axis identifier.</param>
    /// <param name="Value">The design coordinate.</param>
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct AxisValue(uint Tag, float Value);
}
