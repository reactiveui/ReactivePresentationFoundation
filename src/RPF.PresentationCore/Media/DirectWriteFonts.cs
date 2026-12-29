// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using RPF.Presentation.Native;

namespace System.Windows.Media;

/// <summary>Reads Windows installed font metadata in DirectWrite collection order without retaining COM references.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class DirectWriteFonts
{
    /// <summary>Slot of <c>GetSystemFontCollection</c> in the DirectWrite interface.</summary>
    private const int GetSystemFontCollectionSlot = 3;

    /// <summary>Slot of <c>GetFontFamilyCount</c> in the DirectWrite interface.</summary>
    private const int GetFontFamilyCountSlot = 3;

    /// <summary>Slot of <c>GetFontFamily</c> in the DirectWrite interface.</summary>
    private const int GetFontFamilySlot = 4;

    /// <summary>Slot of <c>GetFamilyNames</c> in the DirectWrite interface.</summary>
    private const int GetFamilyNamesSlot = 6;

    /// <summary>Slot of <c>GetFontCount</c> in the DirectWrite interface.</summary>
    private const int GetFontCountSlot = 4;

    /// <summary>Slot of <c>GetFont</c> in the DirectWrite interface.</summary>
    private const int GetFontSlot = 5;

    /// <summary>Slot of <c>GetWeight</c> in the DirectWrite interface.</summary>
    private const int GetWeightSlot = 4;

    /// <summary>Slot of <c>GetStretch</c> in the DirectWrite interface.</summary>
    private const int GetStretchSlot = 5;

    /// <summary>Slot of <c>GetStyle</c> in the DirectWrite interface.</summary>
    private const int GetStyleSlot = 6;

    /// <summary>Slot of <c>GetFaceNames</c> in the DirectWrite interface.</summary>
    private const int GetFaceNamesSlot = 8;

    /// <summary>Slot of <c>GetSimulations</c> in the DirectWrite interface.</summary>
    private const int GetSimulationsSlot = 10;

    /// <summary>Slot of <c>GetCount</c> in the DirectWrite interface.</summary>
    private const int GetCountSlot = 3;

    /// <summary>Slot of <c>GetLocaleNameLength</c> in the DirectWrite interface.</summary>
    private const int GetLocaleNameLengthSlot = 5;

    /// <summary>Slot of <c>GetLocaleName</c> in the DirectWrite interface.</summary>
    private const int GetLocaleNameSlot = 6;

    /// <summary>Slot of <c>GetStringLength</c> in the DirectWrite interface.</summary>
    private const int GetStringLengthSlot = 7;

    /// <summary>Slot of <c>GetString</c> in the DirectWrite interface.</summary>
    private const int GetStringSlot = 8;

    /// <summary>Stack space for a localized font name including its terminator.</summary>
    private const int NameCapacity = 256;

    /// <summary>Gets the physical families and their complete face lists, including native simulations.</summary>
    /// <returns>The installed snapshot, or null when the system collection is unavailable.</returns>
    internal static SystemFontFamily[]? TryRead()
    {
        var id = new Guid("F3744D80-21F7-42EB-B35D-995BC72FC223");
        try
        {
            if (DWriteCreateFactory(0, in id, out var factory) < 0)
            {
                return null;
            }

            using var factoryOwner = new Reference(factory);
            var getCollection = (delegate* unmanaged[MemberFunction]<nint, nint*, int, int>)WicCom.Method(factory, GetSystemFontCollectionSlot);
            nint collection = 0;
            if (getCollection(factory, &collection, 0) < 0)
            {
                return null;
            }

            using var collectionOwner = new Reference(collection);
            return ReadFamilies(factory, collection);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or COMException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Initializes the shared DirectWrite factory.</summary>
    /// <param name="type">The factory sharing mode.</param>
    /// <param name="id">The requested factory interface.</param>
    /// <param name="factory">The owned factory interface.</param>
    /// <returns>The HRESULT.</returns>
    [LibraryImport("dwrite.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DWriteCreateFactory(int type, in Guid id, out nint factory);

    /// <summary>Reads families without reordering localized names or grouping optical sizes together.</summary>
    /// <param name="factory">The DirectWrite 6 factory.</param>
    /// <param name="collection">The installed font collection.</param>
    /// <returns>Families with local font data.</returns>
    private static SystemFontFamily[]? ReadFamilies(nint factory, nint collection)
    {
        var count = Value(collection, GetFontFamilyCountSlot);
        var result = new List<SystemFontFamily>(count);
        for (var i = 0; i < count; i++)
        {
            using var family = At(collection, GetFontFamilySlot, i);
            var names = Names(family.Pointer, GetFamilyNamesSlot);
            if (names.Length == 0)
            {
                continue;
            }

            var item = new SystemFontFamily(SystemFontCatalog.GetPrimaryName(names));
            if (ReadFaces(factory, family.Pointer, item, names))
            {
                result.Add(item);
            }
        }

        return result.Count == 0 ? null : [.. result];
    }

    /// <summary>Stores native style order separately from the physical faces used for matching.</summary>
    /// <param name="factory">The DirectWrite 6 factory.</param>
    /// <param name="family">The DirectWrite family.</param>
    /// <param name="item">The managed family.</param>
    /// <param name="names">Its localized names.</param>
    /// <returns>Whether the family has a local face.</returns>
    private static bool ReadFaces(nint factory, nint family, SystemFontFamily item, (string LocaleName, string Text)[] names)
    {
        var id = new Guid("DA20D8EF-812A-4C43-9802-62EC4ABD7ADF");
        if (Marshal.QueryInterface(family, in id, out var family1) < 0)
        {
            return false;
        }

        using var familyOwner = new Reference(family1);
        var count = Value(family, GetFontCountSlot);
        var styles = new OpenTypeFontFaceTraits[count];
        for (var i = 0; i < count; i++)
        {
            using var owner = At(family, GetFontSlot, i);
            var font = owner.Pointer;
            var traits = new OpenTypeFontFaceTraits(Value(font, GetWeightSlot), Value(font, GetStretchSlot), Value(font, GetStyleSlot));
            styles[i] = traits;
            if (!TryGetSource(factory, family1, i, font, out var path, out var index))
            {
                continue;
            }

            var simulations = (StyleSimulations)Value(font, GetSimulationsSlot);
            if (simulations == StyleSimulations.None)
            {
                item.Add(new(path, index, traits, names, Names(font, GetFaceNamesSlot)) { IsInstalledFace = true });
            }
            else
            {
                item.AddSimulation(traits, path, index, simulations);
            }
        }

        return item.SealInstalled(styles);
    }

    /// <summary>Copies the localized entries from one family or face.</summary>
    /// <param name="owner">The font family or font.</param>
    /// <param name="slot">The localized strings accessor.</param>
    /// <returns>Locale and text pairs in native order.</returns>
    private static (string LocaleName, string Text)[] Names(nint owner, int slot)
    {
        using var strings = Get(owner, slot);
        var value = strings.Pointer;
        var result = new (string LocaleName, string Text)[Value(value, GetCountSlot)];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = (ReadString(value, i, GetLocaleNameLengthSlot, GetLocaleNameSlot), ReadString(value, i, GetStringLengthSlot, GetStringSlot));
        }

        return result;
    }

    /// <summary>Reads a length-prefixed localized string.</summary>
    /// <param name="strings">The localized strings.</param>
    /// <param name="index">The localized entry index.</param>
    /// <param name="lengthSlot">The length method.</param>
    /// <param name="slot">The string method.</param>
    /// <returns>The text without the null terminator.</returns>
    private static string ReadString(nint strings, int index, int lengthSlot, int slot)
    {
        var getLength = (delegate* unmanaged[MemberFunction]<nint, int, int*, int>)WicCom.Method(strings, lengthSlot);
        var getText = (delegate* unmanaged[MemberFunction]<nint, int, char*, int, int>)WicCom.Method(strings, slot);
        var length = 0;
        Marshal.ThrowExceptionForHR(getLength(strings, index, &length));
        var size = checked(length + 1);
        Span<char> buffer = size <= NameCapacity ? stackalloc char[NameCapacity] : new char[size];
        fixed (char* destination = buffer)
        {
            Marshal.ThrowExceptionForHR(getText(strings, index, destination, size));
        }

        return new(buffer[..length]);
    }

    /// <summary>Reads an integer property.</summary>
    /// <param name="owner">The interface.</param>
    /// <param name="slot">The property method.</param>
    /// <returns>The integer value.</returns>
    private static int Value(nint owner, int slot) => ((delegate* unmanaged[MemberFunction]<nint, int>)WicCom.Method(owner, slot))(owner);

    /// <summary>Reads an interface property.</summary>
    /// <param name="owner">The interface.</param>
    /// <param name="slot">The property method.</param>
    /// <returns>The owned reference.</returns>
    private static Reference Get(nint owner, int slot)
    {
        nint value = 0;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[MemberFunction]<nint, nint*, int>)WicCom.Method(owner, slot))(owner, &value));
        return new(value);
    }

    /// <summary>Gets one member of a collection.</summary>
    /// <param name="owner">The collection.</param>
    /// <param name="slot">The accessor.</param>
    /// <param name="index">The member index.</param>
    /// <returns>The owned reference.</returns>
    private static Reference At(nint owner, int slot, int index)
    {
        nint value = 0;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[MemberFunction]<nint, int, nint*, int>)WicCom.Method(owner, slot))(owner, index, &value));
        return new(value);
    }

    /// <summary>Releases the interface when its local scope ends.</summary>
    /// <param name="pointer">An owned interface.</param>
    internal readonly ref struct Reference(nint pointer)
    {
        /// <summary>Gets the borrowed pointer.</summary>
        internal nint Pointer { get; } = pointer;

        /// <summary>Releases the owned reference.</summary>
        internal void Dispose() => WicCom.Release(Pointer);
    }
}
