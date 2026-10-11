// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises the ownership and ordering of multiple Shell results.</summary>
public sealed class WindowsFolderDialogMultiResultTests
{
    /// <summary>The open-dialog object index.</summary>
    private const int Open = 1;

    /// <summary>The result-array object index.</summary>
    private const int Array = 2;

    /// <summary>The first item object index.</summary>
    private const int First = 3;

    /// <summary>The second item object index.</summary>
    private const int Second = 4;

    /// <summary>The item acquisition failure flag.</summary>
    private const int Failure = 5;

    /// <summary>The failed acquisition output flag.</summary>
    private const int ReturnFailedItem = 6;

    /// <summary>The call sequence index.</summary>
    private const int Sequence = 7;

    /// <summary>The parsing format counter index.</summary>
    private const int Format = 8;

    /// <summary>The start of the object pointer table.</summary>
    private const int Pointers = 9;

    /// <summary>The open-dialog GetResults slot.</summary>
    private const int GetResultsSlot = 27;

    /// <summary>The synthetic failure HRESULT.</summary>
    private const int Fail = unchecked((int)0x80004005);

    /// <summary>The IUnknown Release slot.</summary>
    private const int ReleaseSlot = 2;

    /// <summary>The Shell item GetDisplayName slot.</summary>
    private const int GetNameSlot = 5;

    /// <summary>The number of synthetic COM objects.</summary>
    private const int ObjectCount = 5;

    /// <summary>The number of fields per object.</summary>
    private const int ObjectFieldCount = 3;

    /// <summary>The object index field offset.</summary>
    private const int ObjectIndexField = 2;

    /// <summary>The number of result items.</summary>
    private const int ItemCount = 2;

    /// <summary>The base for recording the call sequence.</summary>
    private const int SequenceRadix = 10;

    /// <summary>The expected acquisition and name-reading order.</summary>
    private const int CompleteSequence = 1234;

    /// <summary>The expected acquisition order before the second failure.</summary>
    private const int FailureSequence = 12;

    /// <summary>All interfaces are distinct, both items are acquired before either name is read, and each owned pointer is released.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcquiresBothItemsBeforeReadingNames()
    {
        var result = InvokeReadResults(false, false);
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Names!.Length).IsEqualTo(ItemCount);
        await Assert.That(result.Names![0]).IsEqualTo("C:\\first");
        await Assert.That(result.Names[1]).IsEqualTo("C:\\second");
        await Assert.That(result.Sequence).IsEqualTo(CompleteSequence);
        await Assert.That(result.Format).IsEqualTo(ItemCount);
        await Assert.That(result.DialogReleases).IsEqualTo(0);
        await Assert.That(result.OpenReleases).IsEqualTo(1);
        await Assert.That(result.ArrayReleases).IsEqualTo(1);
        await Assert.That(result.FirstReleases).IsEqualTo(1);
        await Assert.That(result.SecondReleases).IsEqualTo(1);
    }

    /// <summary>A failed second acquisition releases the first item and any pointer returned alongside the failure.</summary>
    /// <param name="returnFailedItem">Whether the failing call returns an owned item pointer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AcquisitionFailureReleasesAllObtainedPointers(bool returnFailedItem)
    {
        var result = InvokeReadResults(true, returnFailedItem);
        await Assert.That(result.Error!.HResult).IsEqualTo(Fail);
        await Assert.That(result.Sequence).IsEqualTo(FailureSequence);
        await Assert.That(result.Format).IsEqualTo(0);
        await Assert.That(result.DialogReleases).IsEqualTo(0);
        await Assert.That(result.OpenReleases).IsEqualTo(1);
        await Assert.That(result.ArrayReleases).IsEqualTo(1);
        await Assert.That(result.FirstReleases).IsEqualTo(1);
        await Assert.That(result.SecondReleases).IsEqualTo(returnFailedItem ? 1 : 0);
    }

    /// <summary>Invokes the result reader against a simulated Shell object graph.</summary>
    /// <param name="fail">Whether the second item acquisition fails.</param>
    /// <param name="returnFailedItem">Whether the failing acquisition returns an item pointer.</param>
    /// <returns>The names, error, and recorded calls.</returns>
    private static unsafe Result InvokeReadResults(bool fail, bool returnFailedItem)
    {
        Span<nint> table = stackalloc nint[GetResultsSlot + 1];
        table.Clear();
        table[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&Query;
        table[ReleaseSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        table[GetNameSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetName;
        table[7] = (nint)(delegate* unmanaged[Stdcall]<nint, uint*, int>)&GetCount;
        table[8] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&GetItem;
        table[GetResultsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetResults;
        Span<nint> state = stackalloc nint[Pointers + ObjectCount];
        state.Clear();
        state[Failure] = fail ? 1 : 0;
        state[ReturnFailedItem] = returnFailedItem ? 1 : 0;
        Span<nint> instances = stackalloc nint[ObjectCount * ObjectFieldCount];
        fixed (nint* vtable = table, shared = state, objects = instances)
        {
            for (var i = 0; i < ObjectCount; i++)
            {
                objects[i * ObjectFieldCount] = (nint)vtable;
                objects[(i * ObjectFieldCount) + 1] = (nint)shared;
                objects[(i * ObjectFieldCount) + ObjectIndexField] = i;
                shared[Pointers + i] = (nint)(objects + (i * ObjectFieldCount));
            }

            string[]? names = null;
            Exception? error = null;
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            try
            {
                names = (string[])type.GetMethod("ReadResults", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [(nint)objects])!;
            }
            catch (TargetInvocationException exception)
            {
                error = exception.InnerException;
            }

            return new(names, error, (int)shared[Sequence], (int)shared[Format], (int)shared[0], (int)shared[Open], (int)shared[Array], (int)shared[First], (int)shared[Second]);
        }
    }

    /// <summary>Returns the simulated open-dialog interface.</summary>
    /// <param name="self">The calling object.</param>
    /// <param name="id">The requested interface identifier.</param>
    /// <param name="result">Receives the interface pointer.</param>
    /// <returns>The HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Query(nint self, Guid* id, nint* result)
    {
        var state = (nint*)((nint*)self)[1];
        if (*id != new Guid("d57c7288-d4ad-4768-be02-9d969532d960"))
        {
            return unchecked((int)0x80004002);
        }

        *result = state[Pointers + Open];
        return 0;
    }

    /// <summary>Records a release of the simulated object.</summary>
    /// <param name="self">The object to release.</param>
    /// <returns>The simulated reference count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe uint Release(nint self)
    {
        var instance = (nint*)self;
        ((nint*)instance[1])[instance[ObjectIndexField]]++;
        return 0;
    }

    /// <summary>Returns the simulated result array.</summary>
    /// <param name="self">The calling object.</param>
    /// <param name="result">Receives the array pointer.</param>
    /// <returns>The HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetResults(nint self, nint* result)
    {
        *result = ((nint*)((nint*)self)[1])[Pointers + Array];
        return 0;
    }

    /// <summary>Returns the number of simulated items.</summary>
    /// <param name="self">The calling object.</param>
    /// <param name="count">Receives the item count.</param>
    /// <returns>The HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetCount(nint self, uint* count)
    {
        *count = ItemCount;
        return 0;
    }

    /// <summary>Returns a simulated item and records its acquisition.</summary>
    /// <param name="self">The calling object.</param>
    /// <param name="index">The item index.</param>
    /// <param name="item">Receives the item pointer.</param>
    /// <returns>The HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetItem(nint self, uint index, nint* item)
    {
        var state = (nint*)((nint*)self)[1];
        state[Sequence] = (state[Sequence] * SequenceRadix) + (nint)index + 1;
        if (index == 1 && state[Failure] != 0)
        {
            *item = state[ReturnFailedItem] != 0 ? state[Pointers + Second] : 0;
            return Fail;
        }

        *item = state[Pointers + First + index];
        return 0;
    }

    /// <summary>Returns the simulated item name and records the requested format.</summary>
    /// <param name="self">The calling object.</param>
    /// <param name="format">The requested name format.</param>
    /// <param name="name">Receives the allocated name.</param>
    /// <returns>The HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int GetName(nint self, uint format, nint* name)
    {
        var instance = (nint*)self;
        var state = (nint*)instance[1];
        state[Sequence] = (state[Sequence] * SequenceRadix) + instance[ObjectIndexField];
        if (format == 0x80028000)
        {
            state[Format]++;
        }

        *name = Marshal.StringToCoTaskMemUni(instance[ObjectIndexField] == First ? "C:\\first" : "C:\\second");
        return 0;
    }

    /// <summary>Captures the reader outcome and simulated object activity.</summary>
    /// <param name="Names">The returned item names.</param>
    /// <param name="Error">The reader error, if any.</param>
    /// <param name="Sequence">The recorded acquisition and name sequence.</param>
    /// <param name="Format">The number of expected format requests.</param>
    /// <param name="DialogReleases">The dialog release count.</param>
    /// <param name="OpenReleases">The open-dialog release count.</param>
    /// <param name="ArrayReleases">The array release count.</param>
    /// <param name="FirstReleases">The first item release count.</param>
    /// <param name="SecondReleases">The second item release count.</param>
    private sealed record Result(string[]? Names, Exception? Error, int Sequence, int Format, int DialogReleases, int OpenReleases, int ArrayReleases, int FirstReleases, int SecondReleases);
}
