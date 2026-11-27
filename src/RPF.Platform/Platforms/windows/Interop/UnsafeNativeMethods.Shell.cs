// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows.Interop;

/// <summary>Declares the COM, message and shell calls that the taskbar and jump list integration make; signatures follow Microsoft Learn.</summary>
internal static unsafe partial class UnsafeNativeMethods
{
    /// <summary>Enters the apartment model that the taskbar interfaces need on the calling thread.</summary>
    /// <param name="reserved">Reserved; zero.</param>
    /// <param name="model">The threading model; 2 is single-threaded apartment.</param>
    /// <returns>An HRESULT; S_FALSE when the thread already entered with the same model.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CoInitializeEx(nint reserved, uint model);

    /// <summary>Creates an instance of a COM class.</summary>
    /// <param name="classId">The class identifier.</param>
    /// <param name="outer">The aggregating object, or zero.</param>
    /// <param name="context">The execution context.</param>
    /// <param name="interfaceId">The interface identifier.</param>
    /// <param name="instance">Receives the interface pointer.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "CoCreateInstance")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int CoCreateInstance(Guid* classId, nint outer, uint context, Guid* interfaceId, out nint instance);

    /// <summary>Frees memory that COM allocated.</summary>
    /// <param name="memory">The memory.</param>
    [LibraryImport("ole32.dll", EntryPoint = "CoTaskMemFree")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void CoTaskMemFree(nint memory);

    /// <summary>Clears a property value and frees what it holds.</summary>
    /// <param name="value">The value.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("ole32.dll", EntryPoint = "PropVariantClear")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int PropVariantClear(byte* value);

    /// <summary>Gets the number of a window message that is registered by name.</summary>
    /// <param name="name">The name of the message.</param>
    /// <returns>The message number, or zero on failure.</returns>
    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial uint RegisterWindowMessage(string name);

    /// <summary>Allows a message through the filter that protects an elevated process from messages of a process with less rights.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="action">The action; 1 allows the message.</param>
    /// <param name="filter">Receives the previous state, or zero for none.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("user32.dll", EntryPoint = "ChangeWindowMessageFilterEx", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int ChangeWindowMessageFilterEx(nint window, uint message, uint action, nint filter);

    /// <summary>Installs a subclass procedure on a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="procedure">The procedure.</param>
    /// <param name="identifier">The identifier of the subclass.</param>
    /// <param name="reference">A value that the procedure gets back.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "SetWindowSubclass")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SetWindowSubclass(nint window, delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint> procedure, nuint identifier, nuint reference);

    /// <summary>Removes a subclass procedure from a window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="procedure">The procedure.</param>
    /// <param name="identifier">The identifier of the subclass.</param>
    /// <returns>Nonzero on success.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "RemoveWindowSubclass")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int RemoveWindowSubclass(nint window, delegate* unmanaged[Stdcall]<nint, uint, nuint, nint, nuint, nuint, nint> procedure, nuint identifier);

    /// <summary>Passes a message to the next procedure of the subclass chain.</summary>
    /// <param name="window">The window.</param>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The first parameter.</param>
    /// <param name="longParameter">The second parameter.</param>
    /// <returns>The result of the message.</returns>
    [LibraryImport("comctl32.dll", EntryPoint = "DefSubclassProc")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial nint DefSubclassProc(nint window, uint message, nuint wordParameter, nint longParameter);

    /// <summary>Creates a shell item for a path.</summary>
    /// <param name="path">The path.</param>
    /// <param name="bindContext">A bind context, or zero.</param>
    /// <param name="interfaceId">The interface identifier.</param>
    /// <param name="item">Receives the interface pointer.</param>
    /// <returns>An HRESULT.</returns>
    [LibraryImport("shell32.dll", EntryPoint = "SHCreateItemFromParsingName", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int SHCreateItemFromParsingName(string path, nint bindContext, Guid* interfaceId, out nint item);

    /// <summary>Tells the shell that a document was used, by path.</summary>
    /// <param name="flags">What <paramref name="item"/> is; 3 is a path.</param>
    /// <param name="item">The path.</param>
    [LibraryImport("shell32.dll", EntryPoint = "SHAddToRecentDocs", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void SHAddToRecentDocs(uint flags, string item);

    /// <summary>Tells the shell that a document was used, by shortcut.</summary>
    /// <param name="flags">What <paramref name="item"/> is; 6 is a shell link.</param>
    /// <param name="item">The shell link.</param>
    [LibraryImport("shell32.dll", EntryPoint = "SHAddToRecentDocs")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial void SHAddToRecentDocsLink(uint flags, nint item);

    /// <summary>Reads the explicit application user model ID of the process.</summary>
    /// <param name="applicationId">Receives the ID, which the caller frees with <see cref="CoTaskMemFree"/>.</param>
    /// <returns>An HRESULT; E_FAIL when the process has none.</returns>
    [LibraryImport("shell32.dll", EntryPoint = "GetCurrentProcessExplicitAppUserModelID")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int GetCurrentProcessExplicitAppUserModelID(out nint applicationId);
}
