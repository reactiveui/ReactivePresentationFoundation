// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using ComDataObject = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the storage media that the OLE contract of <see cref="DataObject"/> takes in the drag loop: as in WPF, any medium is kept
/// (interfaces with a reference of their own) and handed back as a copy, whatever medium the caller asks for.
/// </summary>
public sealed class DataObjectComMediaTests
{
    /// <summary>The name of the format with which the shell drag helper marks a data object as being in the drag loop.</summary>
    private const string InShellDragLoopFormat = "InShellDragLoop";

    /// <summary>A format of the drag helper of the shell.</summary>
    private const string DragContextFormat = "DragContext";

    /// <summary>A format that an application defines.</summary>
    private const string CustomFormat = "application/x-rpf-com-media-test";

    /// <summary>A reference count of two.</summary>
    private const int TwoReferences = 2;

    /// <summary>A reference count of three.</summary>
    private const int ThreeReferences = 3;

    /// <summary>A stream that is set without handing over its reference gets one of its own and comes back, with another reference, when any medium is asked for.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamsAreKeptAndHandedBack()
    {
        var stream = CountedObject.Create();
        ComDataObject com = InDragLoop();
        try
        {
            var format = Format(CustomFormat, TYMED.TYMED_ISTREAM);
            var medium = new STGMEDIUM { tymed = TYMED.TYMED_ISTREAM, unionmember = stream };
            com.SetData(ref format, ref medium, false);
            var afterSet = CountedObject.References(stream);
            var request = Format(CustomFormat, TYMED.TYMED_HGLOBAL);
            com.GetData(ref request, out var back);
            var afterGet = CountedObject.References(stream);

            await Assert.That(afterSet).IsEqualTo(TwoReferences);
            await Assert.That(back.tymed).IsEqualTo(TYMED.TYMED_ISTREAM);
            await Assert.That(back.unionmember).IsEqualTo(stream);
            await Assert.That(afterGet).IsEqualTo(ThreeReferences);
        }
        finally
        {
            // Drops the stored reference, so that the data object does not release the stream after it is freed.
            var format = Format(CustomFormat, TYMED.TYMED_NULL);
            var empty = new STGMEDIUM { tymed = TYMED.TYMED_NULL };
            com.SetData(ref format, ref empty, true);
            CountedObject.Free(stream);
        }
    }

    /// <summary>A storage that is handed over is owned, and setting the format again releases it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandedOverStoragesAreReleasedWhenReplaced()
    {
        var storage = CountedObject.Create();
        try
        {
            ComDataObject com = new DataObject();
            var format = Format(DragContextFormat, TYMED.TYMED_ISTORAGE);
            var medium = new STGMEDIUM { tymed = TYMED.TYMED_ISTORAGE, unionmember = storage };
            com.SetData(ref format, ref medium, true);
            var afterSet = CountedObject.References(storage);
            var empty = new STGMEDIUM { tymed = TYMED.TYMED_NULL };
            com.SetData(ref format, ref empty, true);

            await Assert.That(afterSet).IsEqualTo(1);
            await Assert.That(CountedObject.References(storage)).IsEqualTo(0);
        }
        finally
        {
            CountedObject.Free(storage);
        }
    }

    /// <summary>A handle that cannot be duplicated is kept as an empty medium, which WPF keeps when OleDuplicateData fails, and the call succeeds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandlesThatCannotBeCopiedAreKeptEmpty()
    {
        ComDataObject com = InDragLoop();
        var format = Format(CustomFormat, TYMED.TYMED_GDI);
        var medium = new STGMEDIUM { tymed = TYMED.TYMED_GDI };
        com.SetData(ref format, ref medium, false);
        var request = Format(CustomFormat, TYMED.TYMED_GDI);
        com.GetData(ref request, out var back);

        await Assert.That(back.tymed).IsEqualTo(TYMED.TYMED_NULL);
        await Assert.That(back.unionmember).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>In the drag loop a format that the data object does not have is answered with an empty medium and success, as WPF answers it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFormatsInTheDragLoopAreEmpty()
    {
        ComDataObject com = InDragLoop();
        var request = Format(DataFormats.Rtf, TYMED.TYMED_HGLOBAL);
        com.GetData(ref request, out var back);

        await Assert.That(back.tymed).IsEqualTo(TYMED.TYMED_NULL);
        await Assert.That(back.unionmember).IsEqualTo(IntPtr.Zero);
    }

    /// <summary>Creates a format description.</summary>
    /// <param name="name">The format name.</param>
    /// <param name="tymed">The storage media.</param>
    /// <returns>The description.</returns>
    private static FORMATETC Format(string name, TYMED tymed) => new()
    {
        cfFormat = unchecked((short)DataFormats.GetDataFormat(name).Id),
        dwAspect = DVASPECT.DVASPECT_CONTENT,
        lindex = -1,
        ptd = IntPtr.Zero,
        tymed = tymed,
    };

    /// <summary>Creates a data object that the shell drag helper marked as being in the drag loop.</summary>
    /// <returns>The data object.</returns>
    private static DataObject InDragLoop()
    {
        DataObject data = new();
        data.SetData(InShellDragLoopFormat, BitConverter.GetBytes(1), false);
        return data;
    }

    /// <summary>A native object with only <c>IUnknown</c> that counts its references, standing in for a stream or a storage.</summary>
    private static unsafe class CountedObject
    {
        /// <summary>The slots of <c>IUnknown</c>.</summary>
        private const int Slots = 3;

        /// <summary>The words of an object: the function table and the reference count.</summary>
        private const int Words = 2;

        /// <summary>The function table that every counted object shares.</summary>
        private static readonly nint* Vtable = CreateVtable();

        /// <summary>Creates an object with one reference.</summary>
        /// <returns>The interface pointer.</returns>
        internal static nint Create()
        {
            var block = (nint*)NativeMemory.AllocZeroed(Words, (nuint)sizeof(nint));
            block[0] = (nint)Vtable;
            block[1] = 1;
            return (nint)block;
        }

        /// <summary>Gets the number of references of an object.</summary>
        /// <param name="pointer">The interface pointer.</param>
        /// <returns>The count.</returns>
        internal static int References(nint pointer) => (int)((nint*)pointer)[1];

        /// <summary>Frees an object whatever its count.</summary>
        /// <param name="pointer">The interface pointer.</param>
        internal static void Free(nint pointer) => NativeMemory.Free((void*)pointer);

        /// <summary>Creates the function table.</summary>
        /// <returns>The table.</returns>
        private static nint* CreateVtable()
        {
            var table = (nint*)NativeMemory.AllocZeroed(Slots, (nuint)sizeof(nint));
            table[0] = (nint)(delegate* unmanaged<nint, Guid*, nint*, int>)&QueryInterface;
            table[1] = (nint)(delegate* unmanaged<nint, uint>)&AddRef;
            table[2] = (nint)(delegate* unmanaged<nint, uint>)&Release;
            return table;
        }

        /// <summary>Refuses every interface.</summary>
        /// <param name="self">The object.</param>
        /// <param name="iid">The interface id.</param>
        /// <param name="result">Receives null.</param>
        /// <returns><c>E_NOINTERFACE</c>.</returns>
        [UnmanagedCallersOnly]
        private static int QueryInterface(nint self, Guid* iid, nint* result)
        {
            *result = 0;
            return unchecked((int)0x80004002);
        }

        /// <summary>Adds a reference.</summary>
        /// <param name="self">The object.</param>
        /// <returns>The new count.</returns>
        [UnmanagedCallersOnly]
        private static uint AddRef(nint self)
        {
            var count = ((nint*)self)[1] + 1;
            ((nint*)self)[1] = count;
            return (uint)count;
        }

        /// <summary>Releases a reference.</summary>
        /// <param name="self">The object.</param>
        /// <returns>The new count.</returns>
        [UnmanagedCallersOnly]
        private static uint Release(nint self)
        {
            var count = ((nint*)self)[1] - 1;
            ((nint*)self)[1] = count;
            return (uint)count;
        }
    }
}
