// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the Windows folder dialog's configuration without displaying UI.</summary>
[NotInParallel]
public sealed partial class WindowsFolderDialogConfigureTests
{
    /// <summary>The generic COM failure HRESULT.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>The invalid argument HRESULT.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>The COM apartment-threaded initialization flag.</summary>
    private const uint ApartmentThreaded = 2;

    /// <summary>The SetOptions vtable index.</summary>
    private const int OptionsSlot = 9;

    /// <summary>The SetDefaultFolder vtable index.</summary>
    private const int DefaultFolderSlot = 11;

    /// <summary>The SetFolder vtable index.</summary>
    private const int FolderSlot = 12;

    /// <summary>The SetFileName vtable index.</summary>
    private const int NameSlot = 15;

    /// <summary>The SetTitle vtable index.</summary>
    private const int TitleSlot = 17;

    /// <summary>The AddPlace vtable index.</summary>
    private const int PlaceSlot = 21;

    /// <summary>The SetClientGuid vtable index.</summary>
    private const int ClientGuidSlot = 24;

    /// <summary>The SetNavigationRoot vtable index.</summary>
    private const int RootSlot = 28;

    /// <summary>The ordered calls received by the fake dialog.</summary>
    private static readonly List<string> Calls = [];

    /// <summary>The slot configured to fail.</summary>
    private static int _failureSlot;

    /// <summary>The HRESULT returned by the failing slot.</summary>
    private static int _failureResult;

    /// <summary>The client GUID supplied to the fake dialog.</summary>
    private static Guid _clientGuid;

    /// <summary>The options supplied to the fake dialog.</summary>
    private static uint _options;

    /// <summary>The title supplied to the fake dialog.</summary>
    private static string? _title;

    /// <summary>The name supplied to the fake dialog.</summary>
    private static string? _name;

    /// <summary>The position supplied when adding a place.</summary>
    private static int _placePosition;

    /// <summary>Checks that the native calls preserve WPF's ordering and values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureAppliesClientTextAndOptionsInOrder()
    {
        var clientGuid = new Guid("32b955c5-d5a3-42c4-a833-a3b957ebc903");
        var model = new OpenFolderDialog
        {
            ClientGuid = clientGuid,
            Title = "Choose a folder",
            FolderName = "chosen",
            Multiselect = true,
            AddToRecent = false,
            DereferenceLinks = false,
            ShowHiddenItems = true,
            ValidateNames = false,
        };

        InvokeConfigure(model);
        await Assert.That(string.Join(",", Calls)).IsEqualTo("client,title,name,options");
        await Assert.That(_clientGuid).IsEqualTo(clientGuid);
        await Assert.That(_title).IsEqualTo("Choose a folder");
        await Assert.That(_name).IsEqualTo("chosen");
        await Assert.That(_options).IsEqualTo(0x32101b60U);
    }

    /// <summary>Empty title and name are still sent to the Shell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigurePassesEmptyTitleAndName()
    {
        InvokeConfigure(new());
        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options");
        await Assert.That(_title).IsEqualTo(string.Empty);
        await Assert.That(_name).IsEqualTo(string.Empty);
        await Assert.That(_options).IsEqualTo(0x20001860U);
    }

    /// <summary>A failing native configuration call aborts subsequent calls.</summary>
    /// <param name="slot">The method that fails.</param>
    /// <param name="expectedCalls">The expected sequence through the failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(24, "client")]
    [Arguments(17, "client,title")]
    [Arguments(15, "client,title,name")]
    [Arguments(9, "client,title,name,options")]
    public async Task ConfigurePropagatesFailureAndStops(int slot, string expectedCalls)
    {
        TargetInvocationException? failure = null;
        try
        {
            InvokeConfigure(new OpenFolderDialog { ClientGuid = Guid.NewGuid() }, slot, Failure);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException?.HResult).IsEqualTo(Failure);
        await Assert.That(string.Join(",", Calls)).IsEqualTo(expectedCalls);
    }

    /// <summary>Resolved directory hints and custom places surround text and options in the WPF sequence.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConfigureAppliesResolvedFoldersAndPlacesInOrder()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Resolving Shell items requires Windows.");
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        try
        {
            var path = Path.GetTempPath();
            var model = new OpenFolderDialog
            {
                ClientGuid = Guid.NewGuid(),
                DefaultDirectory = path,
                InitialDirectory = path,
                RootDirectory = path,
                CustomPlaces = [new FileDialogCustomPlace(path)],
            };
            InvokeConfigure(model);
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("client,default,folder,root,title,name,options,place");
        await Assert.That(_placePosition).IsEqualTo(0);
    }

    /// <summary>WPF ignores E_INVALIDARG for an unusable custom place but propagates other errors.</summary>
    /// <param name="result">The HRESULT returned by AddPlace.</param>
    /// <param name="throws">Whether the HRESULT should be propagated.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(InvalidArgument, false)]
    [Arguments(Failure, true)]
    public async Task ConfigureHandlesPlaceHResults(int result, bool throws)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Resolving Shell items requires Windows.");
            return;
        }

        var initialized = NativeMethods.CoInitializeEx(0, ApartmentThreaded) >= 0;
        TargetInvocationException? failure = null;
        try
        {
            try
            {
                InvokeConfigure(new OpenFolderDialog { CustomPlaces = [new FileDialogCustomPlace(Path.GetTempPath())] }, PlaceSlot, result);
            }
            catch (TargetInvocationException exception)
            {
                failure = exception;
            }
        }
        finally
        {
            if (initialized)
            {
                NativeMethods.CoUninitialize();
            }
        }

        await Assert.That(failure is not null).IsEqualTo(throws);
        if (throws)
        {
            await Assert.That(failure?.InnerException?.HResult).IsEqualTo(result);
        }

        await Assert.That(string.Join(",", Calls)).IsEqualTo("title,name,options,place");
    }

    /// <summary>Invokes the native configuration routine with a fake COM dialog.</summary>
    /// <param name="model">The dialog model.</param>
    /// <param name="failureSlot">The vtable slot that should fail.</param>
    /// <param name="failureResult">The HRESULT to return on failure.</param>
    private static unsafe void InvokeConfigure(OpenFolderDialog model, int failureSlot = -1, int failureResult = 0)
    {
        Calls.Clear();
        _failureSlot = failureSlot;
        _failureResult = failureResult;
        _clientGuid = default;
        _options = 0;
        _title = null;
        _name = null;
        _placePosition = -1;
        Span<nint> slots = stackalloc nint[29];
        slots.Clear();
        slots[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&QueryInterface;
        slots[2] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Release;
        slots[9] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&SetOptions;
        slots[11] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetDefaultFolder;
        slots[12] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetFolder;
        slots[15] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&SetName;
        slots[17] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&SetTitle;
        slots[21] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, int>)&AddPlace;
        slots[24] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, int>)&SetClientGuid;
        slots[28] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&SetRoot;
        fixed (nint* table = slots)
        {
            var instance = (nint)table;
            var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            _ = type.GetMethod("Configure", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [(nint)(&instance), model]);
        }
    }

    /// <summary>Records a call and returns its configured HRESULT.</summary>
    /// <param name="call">The call name.</param>
    /// <param name="slot">The vtable slot.</param>
    /// <returns>The configured HRESULT.</returns>
    private static int Record(string call, int slot)
    {
        Calls.Add(call);
        return _failureSlot == slot ? _failureResult : 0;
    }

    /// <summary>Provides the fake dialog interface.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="id">The requested interface ID.</param>
    /// <param name="result">Receives the fake interface.</param>
    /// <returns>A success HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int QueryInterface(nint instance, Guid* id, nint* result)
    {
        *result = instance;
        return 0;
    }

    /// <summary>Releases the fake interface.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <returns>The reference count.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Release(nint instance) => 1;

    /// <summary>Records the client GUID.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="value">The client GUID.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetClientGuid(nint instance, Guid* value)
    {
        _clientGuid = *value;
        return Record("client", ClientGuidSlot);
    }

    /// <summary>Records the default folder.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="folder">The Shell folder.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetDefaultFolder(nint instance, nint folder) => Record("default", DefaultFolderSlot);

    /// <summary>Records the initial folder.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="folder">The Shell folder.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetFolder(nint instance, nint folder) => Record("folder", FolderSlot);

    /// <summary>Records the navigation root.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="folder">The Shell folder.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetRoot(nint instance, nint folder) => Record("root", RootSlot);

    /// <summary>Records the dialog title.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="text">The title.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetTitle(nint instance, char* text)
    {
        _title = Marshal.PtrToStringUni((nint)text);
        return Record("title", TitleSlot);
    }

    /// <summary>Records the folder name.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="text">The folder name.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int SetName(nint instance, char* text)
    {
        _name = Marshal.PtrToStringUni((nint)text);
        return Record("name", NameSlot);
    }

    /// <summary>Records the dialog options.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="options">The options.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetOptions(nint instance, uint options)
    {
        _options = options;
        return Record("options", OptionsSlot);
    }

    /// <summary>Records the custom place and position.</summary>
    /// <param name="instance">The fake dialog.</param>
    /// <param name="item">The Shell item.</param>
    /// <param name="position">The place position.</param>
    /// <returns>The configured HRESULT.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int AddPlace(nint instance, nint item, int position)
    {
        _placePosition = position;
        return Record("place", PlaceSlot);
    }

    /// <summary>Native COM apartment initialization methods.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Initializes COM for the current thread.</summary>
        /// <param name="reserved">Reserved; must be zero.</param>
        /// <param name="apartment">The apartment model.</param>
        /// <returns>The initialization HRESULT.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial int CoInitializeEx(nint reserved, uint apartment);

        /// <summary>Balances a successful COM initialization.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("ole32.dll")]
        internal static partial void CoUninitialize();
    }
}
