// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace Microsoft.Win32;

/// <summary>Presents the Windows Shell folder picker without runtime COM marshalling.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class WindowsFolderDialog
{
    /// <summary>The HRESULT returned when the user cancels.</summary>
    private const int Cancelled = unchecked((int)0x800704C7);

    /// <summary>The Shell result for a missing file.</summary>
    private const int FileNotFound = unchecked((int)0x80070002);

    /// <summary>The Shell result for a missing path.</summary>
    private const int PathNotFound = unchecked((int)0x80070003);

    /// <summary>STA initialization with obsolete OLE 1 DDE disabled.</summary>
    private const uint ApartmentFlags = 6;

    /// <summary>The caller already uses a different COM apartment model.</summary>
    private const int ChangedApartmentMode = unchecked((int)0x80010106);

    /// <summary>The IFileDialog.SetDefaultFolder virtual method slot.</summary>
    private const int SetDefaultFolderSlot = 11;

    /// <summary>The IFileDialog.SetFolder virtual method slot.</summary>
    private const int SetFolderSlot = 12;

    /// <summary>The IFileDialog.SetTitle virtual method slot.</summary>
    private const int SetTitleSlot = 17;

    /// <summary>The IFileDialog.SetFileName virtual method slot.</summary>
    private const int SetFileNameSlot = 15;

    /// <summary>The IFileDialog.SetDefaultExtension virtual method slot.</summary>
    private const int SetDefaultExtensionSlot = 22;

    /// <summary>The buffer size WPF uses to resolve a known-folder path.</summary>
    private const int KnownFolderPathCapacity = 260;

    /// <summary>The interface requested by WPF when parsing a Shell path.</summary>
    private static readonly Guid ShellItem2Id = new("7e9fb0d3-919f-4307-ab2e-9b1860310c93");

    /// <summary>The interface WPF queries before processing the acceptance callback.</summary>
    private static readonly Guid OleWindowId = new("00000114-0000-0000-c000-000000000046");

    /// <summary>The interface used by WPF for multiple selected items.</summary>
    private static readonly Guid FileOpenDialogId = new("d57c7288-d4ad-4768-be02-9d969532d960");

    /// <summary>The interface common to Shell open and save dialogs.</summary>
    private static readonly Guid FileDialogId = new("42f85136-db7e-439c-85f1-e4075d135fc8");

    /// <summary>Shows the picker on the calling apartment thread.</summary>
    /// <param name="model">The options and selection callback.</param>
    /// <param name="owner">The optional native owner window.</param>
    /// <returns>Whether the user accepted the selection.</returns>
    internal static bool Show(OpenFolderDialog model, nint owner = 0)
    {
        var initialized = InitializeApartment();
        nint dialog = 0;
        WindowsFolderDialogCallbackState callbacks;
        bool accepted;
        try
        {
            callbacks = new();
            var classId = new Guid("dc1c5a9c-e88a-4dde-a5a1-60f82a20aef7");
            var interfaceId = FileOpenDialogId;
            Marshal.ThrowExceptionForHR(NativeMethods.CreateInstance(in classId, 0, 1, in interfaceId, out dialog));
            Configure(dialog, model);
            accepted = ShowCore(dialog, new WindowsFolderDialogEvents(model, callbacks), owner, callbacks);
        }
        finally
        {
            Release(dialog);
            if (initialized)
            {
                NativeMethods.UninitializeCom();
            }
        }

        callbacks.Error?.Throw();
        return accepted;
    }

    /// <summary>Shows an open or save dialog using the Windows Shell.</summary>
    /// <param name="model">The file-dialog settings and acceptance callback.</param>
    /// <param name="owner">The optional native owner window.</param>
    /// <returns>Whether the user accepted the selection.</returns>
    internal static bool Show(FileDialog model, nint owner = 0)
    {
        var initialized = InitializeApartment();
        nint dialog = 0;
        WindowsFolderDialogCallbackState callbacks;
        bool accepted;
        try
        {
            callbacks = new();
            var classId = FileDialogClassId(model);
            var interfaceId = FileDialogId;
            Marshal.ThrowExceptionForHR(NativeMethods.CreateInstance(in classId, 0, 1, in interfaceId, out dialog));
            ConfigureFileDialog(dialog, model);
            var events = new WindowsFileDialogEvents(model, callbacks, WindowsFileDialogPrompts.Confirm, WindowsFileDialogPrompts.Message);
            accepted = ShowCore(dialog, events, owner, callbacks);
        }
        finally
        {
            Release(dialog);
            if (initialized)
            {
                NativeMethods.UninitializeCom();
            }
        }

        callbacks.Error?.Throw();
        return accepted;
    }

    /// <summary>Chooses the Shell class corresponding to the managed file dialog.</summary>
    /// <param name="model">The open or save dialog.</param>
    /// <returns>The Shell class identifier.</returns>
    internal static Guid FileDialogClassId(FileDialog model) => model is SaveFileDialog
        ? new("c0b4e2f3-ba21-4773-8dba-335ec946eb8b")
        : new("dc1c5a9c-e88a-4dde-a5a1-60f82a20aef7");

    /// <summary>Gets all accepted Shell items while OnFileOk is running.</summary>
    /// <param name="dialog">The borrowed IFileDialog callback pointer.</param>
    /// <returns>The absolute parsing names.</returns>
    internal static string?[] ReadResults(nint dialog)
    {
        nint openDialog = 0;
        var id = FileOpenDialogId;
        var queryResult = ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Table(dialog)[0])(dialog, &id, &openDialog);
        if (queryResult < 0)
        {
            return [ReadSingleResult(dialog)];
        }

        try
        {
            return ReadOpenResults(openDialog);
        }
        finally
        {
            Release(openDialog);
        }
    }

    /// <summary>Reads the selected Shell filter index using WPF's unchecked conversion.</summary>
    /// <param name="dialog">The borrowed IFileDialog interface.</param>
    /// <returns>The selected index.</returns>
    internal static int ReadFileTypeIndex(nint dialog)
    {
        uint index = 0;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint*, int>)Table(dialog)[6])(dialog, &index));
        return unchecked((int)index);
    }

    /// <summary>Queries the callback dialog's window as WPF does before reading results.</summary>
    /// <param name="dialog">The borrowed IFileDialog callback interface.</param>
    /// <returns>The window handle reported by the Shell.</returns>
    internal static nint ObserveDialogWindow(nint dialog)
    {
        if (dialog == 0)
        {
            throw new ArgumentNullException(nameof(dialog));
        }

        nint window = 0;
        var id = OleWindowId;
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Table(dialog)[0])(dialog, &id, &window));
        try
        {
            nint handle = 0;

            // IOleWindow.GetWindow is PreserveSig in WPF; its HRESULT is ignored.
            _ = ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Table(window)[3])(window, &handle);
            return handle;
        }
        finally
        {
            Release(window);
        }
    }

    /// <summary>Closes a dialog after a managed callback failed.</summary>
    /// <param name="dialog">The IFileDialog pointer.</param>
    internal static void CloseAfterCallbackFailure(nint dialog) =>
        ((delegate* unmanaged[Stdcall]<nint, int, int>)Table(dialog)[23])(dialog, Cancelled);

    /// <summary>Applies WPF's Shell-path error handling and owns failed results.</summary>
    /// <param name="result">The Shell parsing HRESULT.</param>
    /// <param name="item">The returned interface pointer.</param>
    /// <returns>The successful item, or zero for a missing path.</returns>
    internal static nint HandleParseResult(int result, nint item)
    {
        if (result >= 0)
        {
            return item;
        }

        Release(item);
        if (result is FileNotFound or PathNotFound)
        {
            return 0;
        }

        const uint win32Facility = 7;
        var error = Marshal.GetExceptionForHR(result, (nint)(-1))!;
        if (error.GetType() == typeof(COMException) && ((uint)result >> 16 & 0x1fff) == win32Facility)
        {
            throw new Win32Exception(result & 0xffff);
        }

        throw error;
    }

    /// <summary>Applies WPF's file-specific Shell configuration after common item options.</summary>
    /// <param name="dialog">The borrowed Shell dialog.</param>
    /// <param name="model">The live file-dialog options.</param>
    internal static void ConfigureFileDialog(nint dialog, FileDialog model)
    {
        ConfigureItemDialog(dialog, model);
        SetText(dialog, model.DefaultExt, SetDefaultExtensionSlot);
        var filter = model.Filter;
        if (filter.Length == 0)
        {
            return;
        }

        SetFileTypes(dialog, model, filter.Split('|'));
    }

    /// <summary>Initializes COM unless the caller already has a different apartment model.</summary>
    /// <returns>Whether this call requires a matching uninitialization.</returns>
    private static bool InitializeApartment()
    {
        var result = NativeMethods.InitializeCom(0, ApartmentFlags);
        if (result == ChangedApartmentMode)
        {
            return false;
        }

        Marshal.ThrowExceptionForHR(result);
        return true;
    }

    /// <summary>Reads all Shell results from the open-dialog interface.</summary>
    /// <param name="dialog">The borrowed open-dialog interface.</param>
    /// <returns>The selected parsing names.</returns>
    private static string?[] ReadOpenResults(nint dialog)
    {
        nint items = 0;
        try
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Table(dialog)[27])(dialog, &items));
            uint count = 0;
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint*, int>)Table(items)[7])(items, &count));
            var shellItems = new nint[checked((int)count)];
            try
            {
                for (uint index = 0; index < count; index++)
                {
                    nint item = 0;
                    try
                    {
                        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Table(items)[8])(items, index, &item));
                    }
                    finally
                    {
                        shellItems[index] = item;
                    }
                }

                var result = new string?[shellItems.Length];
                for (var index = 0; index < result.Length; index++)
                {
                    result[index] = ReadParsingName(shellItems[index]);
                }

                return result;
            }
            finally
            {
                foreach (var item in shellItems)
                {
                    Release(item);
                }
            }
        }
        finally
        {
            Release(items);
        }
    }

    /// <summary>Reads the single-result fallback from the callback dialog.</summary>
    /// <param name="dialog">The borrowed IFileDialog pointer.</param>
    /// <returns>The absolute parsing name.</returns>
    private static string? ReadSingleResult(nint dialog)
    {
        nint item = 0;
        try
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint*, int>)Table(dialog)[20])(dialog, &item));
            return ReadParsingName(item);
        }
        finally
        {
            Release(item);
        }
    }

    /// <summary>Reads the Shell's desktop-absolute parsing name.</summary>
    /// <param name="item">The borrowed Shell item.</param>
    /// <returns>The parsing name.</returns>
    private static string? ReadParsingName(nint item)
    {
        nint name = 0;
        try
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Table(item)[5])(item, 0x80028000, &name));

            // WPF preserves an S_OK/null Shell name as a null selection element.
            return Marshal.PtrToStringUni(name);
        }
        finally
        {
            Marshal.FreeCoTaskMem(name);
        }
    }

    /// <summary>Subscribes for selection validation until the modal call returns.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="events">The event sink kept alive for the modal call.</param>
    /// <param name="owner">The owner argument.</param>
    /// <param name="callbacks">The first failure shared by native callbacks.</param>
    /// <returns>The native result.</returns>
    private static bool ShowCore(nint dialog, IWindowsFolderDialogEvents events, nint owner, WindowsFolderDialogCallbackState callbacks)
    {
        var sink = ComInterfaceMarshaller<IWindowsFolderDialogEvents>.ConvertToUnmanaged(events);
        uint cookie = 0;
        var subscribed = false;
        try
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, void*, uint*, int>)Table(dialog)[7])(dialog, sink, &cookie));
            subscribed = true;
            int result;
            using (var loop = WindowsDialogLoop.Start(dialog, callbacks))
            {
                result = ((delegate* unmanaged[Stdcall]<nint, nint, int>)Table(dialog)[3])(dialog, owner);
            }

            return callbacks.Error is null && result >= 0;
        }
        finally
        {
            try
            {
                if (subscribed)
                {
                    Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, int>)Table(dialog)[8])(dialog, cookie));
                }
            }
            finally
            {
                ComInterfaceMarshaller<IWindowsFolderDialogEvents>.Free(sink);
                GC.KeepAlive(events);
            }
        }
    }

    /// <summary>Applies the WPF common item options to IFileDialog.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="model">The model argument.</param>
    private static void Configure(nint dialog, OpenFolderDialog model) => ConfigureItemDialog(dialog, model);

    /// <summary>Applies the common item-dialog settings shared by Shell folder and file dialogs.</summary>
    /// <param name="dialog">The borrowed Shell dialog.</param>
    /// <param name="model">The live item-dialog options.</param>
    private static void ConfigureItemDialog(nint dialog, CommonItemDialog model)
    {
        if (model.ClientGuid is { } clientId)
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, Guid*, int>)Table(dialog)[24])(dialog, &clientId));
        }

        SetFolder(dialog, model.DefaultDirectory, SetDefaultFolderSlot);
        if (!string.IsNullOrEmpty(model.InitialDirectory))
        {
            SetInitialFolder(dialog, model, ParseItem, Release);
        }

        SetNavigationRoot(dialog, model.RootDirectory);
        SetText(dialog, model.Title, SetTitleSlot);
        SetText(dialog, model is OpenFolderDialog folder ? folder.FolderName : ((FileDialog)model).FileName, SetFileNameSlot);
        var options = GetOptions(model);
        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, int>)Table(dialog)[9])(dialog, options));
        if (model.CustomPlaces is not { Count: not 0 } places)
        {
            return;
        }

        foreach (var place in places)
        {
            AddPlace(dialog, place);
        }
    }

    /// <summary>Passes filter pairs to the Shell and then samples the selected filter index.</summary>
    /// <param name="dialog">The borrowed Shell dialog.</param>
    /// <param name="model">The live file-dialog options.</param>
    /// <param name="tokens">Alternating descriptions and patterns, including empty fields.</param>
    private static void SetFileTypes(nint dialog, FileDialog model, string[] tokens)
    {
        const int PairSize = 2;
        var specs = new ShellFilterSpec[tokens.Length / PairSize];
        try
        {
            for (var index = 0; index < specs.Length; index++)
            {
                specs[index].Name = Marshal.StringToCoTaskMemUni(tokens[index * PairSize]);
                specs[index].Pattern = Marshal.StringToCoTaskMemUni(tokens[(index * PairSize) + 1]);
            }

            fixed (ShellFilterSpec* values = specs)
            {
                Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, ShellFilterSpec*, int>)Table(dialog)[4])(dialog, (uint)specs.Length, values));
            }

            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, uint, int>)Table(dialog)[5])(dialog, unchecked((uint)model.FilterIndex)));
        }
        finally
        {
            foreach (var spec in specs)
            {
                Marshal.FreeCoTaskMem(spec.Name);
                Marshal.FreeCoTaskMem(spec.Pattern);
            }
        }
    }

    /// <summary>Combines the WPF options with folder picker defaults.</summary>
    /// <param name="model">The managed options.</param>
    /// <returns>The FILEOPENDIALOGOPTIONS value.</returns>
    private static uint GetOptions(CommonItemDialog model)
    {
        // FORCEFILESYSTEM | DEFAULTNOMINIMODE; individual dialogs add their own options.
        var options = 0x20000040U;
        options |= model is OpenFolderDialog folder ? GetFolderOptions(folder) : GetFileOptions((FileDialog)model);
        options |= model.AddToRecent ? 0 : 0x02000000U;
        options |= model.DereferenceLinks ? 0 : 0x00100000U;
        options |= model.ShowHiddenItems ? 0x10000000U : 0;
        options |= model.ValidateNames ? 0 : 0x100U;
        return options;
    }

    /// <summary>Builds the pick-folders, path-exists, file-exists and multiple-selection flags.</summary>
    /// <param name="folder">The folder-dialog options.</param>
    /// <returns>The folder-specific flags.</returns>
    private static uint GetFolderOptions(OpenFolderDialog folder)
        => 0x1820U | (folder.Multiselect ? 0x200U : 0);

    /// <summary>Builds the file-specific Shell flags.</summary>
    /// <param name="file">The open or save options.</param>
    /// <returns>The file-specific flags.</returns>
    private static uint GetFileOptions(FileDialog file)
    {
        var options = file.CheckPathExists ? 0x800U : 0;
        options |= file.CheckFileExists ? 0x1000U : 0;
        options |= file.RestoreDirectory ? 0x8U : 0;
        if (file is OpenFileDialog open)
        {
            options |= open.Multiselect ? 0x200U : 0;
            options |= open.ForcePreviewPane ? 0x40000000U : 0;
        }
        else if (file is SaveFileDialog save)
        {
            options |= save.CreateTestFile ? 0 : 0x10000U;
        }

        return options;
    }

    /// <summary>Applies an optional directory if it resolves.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="path">The path argument.</param>
    /// <param name="slot">The slot argument.</param>
    private static void SetFolder(nint dialog, string path, int slot)
    {
        var item = ParseItem(path);
        try
        {
            if (item != 0)
            {
                SetFolderItem(dialog, item, slot, setDefaultFirst: false);
            }
        }
        finally
        {
            Release(item);
        }
    }

    /// <summary>Resolves the initial folder before sampling the current default-folder hint.</summary>
    /// <param name="dialog">The native dialog.</param>
    /// <param name="model">The live dialog options.</param>
    /// <param name="parse">The Shell-item resolver.</param>
    /// <param name="release">Releases the resolved Shell item.</param>
    private static void SetInitialFolder(nint dialog, CommonItemDialog model, Func<string, nint> parse, Action<nint> release)
    {
        var item = parse(model.InitialDirectory);
        try
        {
            if (item != 0)
            {
                SetFolderItem(dialog, item, SetFolderSlot, string.IsNullOrEmpty(model.DefaultDirectory));
            }
        }
        finally
        {
            release(item);
        }
    }

    /// <summary>Applies an already resolved item to the requested folder slots.</summary>
    /// <param name="dialog">The native dialog.</param>
    /// <param name="item">The resolved Shell item.</param>
    /// <param name="slot">The final folder slot.</param>
    /// <param name="setDefaultFirst">Whether to set the default folder first.</param>
    private static void SetFolderItem(nint dialog, nint item, int slot, bool setDefaultFirst)
    {
        if (setDefaultFirst)
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, int>)Table(dialog)[SetDefaultFolderSlot])(dialog, item));
        }

        Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, int>)Table(dialog)[slot])(dialog, item));
    }

    /// <summary>Uses IFileDialog2 for the optional navigation root.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="path">The path argument.</param>
    private static void SetNavigationRoot(nint dialog, string path)
    {
        var item = ParseItem(path);
        nint dialog2 = 0;
        try
        {
            if (item == 0)
            {
                return;
            }

            var interfaceId = new Guid("61744fc7-85b5-4791-a9b0-272276309b13");
            var result = ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Table(dialog)[0])(dialog, &interfaceId, &dialog2);
            if (result >= 0)
            {
                Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, int>)Table(dialog2)[28])(dialog2, item));
            }
        }
        finally
        {
            Release(dialog2);
            Release(item);
        }
    }

    /// <summary>Adds a valid shortcut at the bottom of the Shell places list.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="place">The place argument.</param>
    private static void AddPlace(nint dialog, FileDialogCustomPlace place)
    {
        var item = ParseItem(ResolveKnownFolderPath(place.KnownFolder) ?? place.Path);
        try
        {
            if (item != 0)
            {
                try
                {
                    Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, nint, int, int>)Table(dialog)[21])(dialog, item, 0));
                }
                catch (ArgumentException)
                {
                    // WPF ignores argument failures for Shell items that cannot be places.
                }
            }
        }
        finally
        {
            Release(item);
        }
    }

    /// <summary>Resolves a known folder to a filesystem path using WPF's fixed-size buffer.</summary>
    /// <param name="folderId">The known-folder identifier.</param>
    /// <returns>The path, or null if no path can be resolved.</returns>
    private static string? ResolveKnownFolderPath(Guid folderId)
    {
        if (folderId == Guid.Empty)
        {
            return null;
        }

        var path = stackalloc char[KnownFolderPathCapacity];
        var result = NativeMethods.GetFolderPath(in folderId, 0, 0, path, KnownFolderPathCapacity);
        return result >= 0 ? new string(path) : null;
    }

    /// <summary>Parses an optional path; nonexistent hints are ignored as in WPF.</summary>
    /// <param name="path">The path argument.</param>
    /// <returns>The native result.</returns>
    private static nint ParseItem(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return 0;
        }

        var result = NativeMethods.CreateItem(path, 0, in ShellItem2Id, out var item);
        return HandleParseResult(result, item);
    }

    /// <summary>Passes a UTF-16 string directly to the Shell interface.</summary>
    /// <param name="dialog">The dialog argument.</param>
    /// <param name="text">The text argument.</param>
    /// <param name="slot">The slot argument.</param>
    private static void SetText(nint dialog, string text, int slot)
    {
        fixed (char* characters = text)
        {
            Marshal.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<nint, char*, int>)Table(dialog)[slot])(dialog, characters));
        }
    }

    /// <summary>Gets an unmanaged COM virtual method table.</summary>
    /// <param name="instance">The instance argument.</param>
    /// <returns>The native result.</returns>
    private static void** Table(nint instance) => *(void***)instance;

    /// <summary>Releases an owned interface reference.</summary>
    /// <param name="instance">The instance argument.</param>
    private static void Release(nint instance)
    {
        if (instance == 0)
        {
            return;
        }

        _ = ((delegate* unmanaged[Stdcall]<nint, uint>)Table(instance)[2])(instance);
    }

    /// <summary>Native COMDLG_FILTERSPEC containing two borrowed UTF-16 pointers.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct ShellFilterSpec
    {
        /// <summary>Gets or sets the filter description pointer.</summary>
        internal nint Name { readonly get; set; }

        /// <summary>Gets or sets the filter pattern pointer.</summary>
        internal nint Pattern { readonly get; set; }
    }
}
