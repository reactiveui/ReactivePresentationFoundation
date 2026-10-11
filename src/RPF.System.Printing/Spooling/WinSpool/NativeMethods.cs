// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace System.Printing.Spooling.WinSpool;

/// <summary>The functions of the Windows spooler, of GDI and of the XPS print API the print system calls.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class NativeMethods
{
    /// <summary>The library of the spooler.</summary>
    private const string Spooler = "winspool.drv";

    /// <summary>The library of GDI.</summary>
    private const string Gdi = "gdi32.dll";

    /// <summary>Opens a printer or a print server.</summary>
    /// <param name="name">The name; null for the local server.</param>
    /// <param name="handle">The handle.</param>
    /// <param name="defaults">The PRINTER_DEFAULTS with the access to ask for; may be null.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "OpenPrinterW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool OpenPrinter(string? name, out nint handle, PrinterDefaults* defaults);

    /// <summary>Closes a handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ClosePrinter(nint handle);

    /// <summary>Gets the name of the default printer.</summary>
    /// <param name="buffer">The buffer for the name.</param>
    /// <param name="size">The size of the buffer in characters; receives the size needed.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "GetDefaultPrinterW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetDefaultPrinter(char* buffer, ref uint size);

    /// <summary>Sets the default printer.</summary>
    /// <param name="name">The name of the printer.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "SetDefaultPrinterW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetDefaultPrinter(string name);

    /// <summary>Adds a connection to a printer.</summary>
    /// <param name="name">The path of the printer.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "AddPrinterConnectionW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool AddPrinterConnection(string name);

    /// <summary>Removes a connection to a printer.</summary>
    /// <param name="name">The path of the printer.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "DeletePrinterConnectionW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DeletePrinterConnection(string name);

    /// <summary>Lists printers.</summary>
    /// <param name="flags">The kinds of printers.</param>
    /// <param name="name">The name of a server; may be null.</param>
    /// <param name="level">The level of the structures.</param>
    /// <param name="buffer">The buffer for the structures.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <param name="returned">The number of structures.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "EnumPrintersW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool EnumPrinters(uint flags, string? name, uint level, byte* buffer, uint size, out uint needed, out uint returned);

    /// <summary>Reads a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="level">The level of the structure.</param>
    /// <param name="buffer">The buffer for the structure.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "GetPrinterW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetPrinter(SafeHandle handle, uint level, byte* buffer, uint size, out uint needed);

    /// <summary>Writes a printer, or sends it a command.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="level">The level of the structure; zero for a command.</param>
    /// <param name="printer">The structure; null for a command.</param>
    /// <param name="command">The command; zero for none.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "SetPrinterW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetPrinter(SafeHandle handle, uint level, byte* printer, uint command);

    /// <summary>Removes a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DeletePrinter(SafeHandle handle);

    /// <summary>Installs a printer.</summary>
    /// <param name="server">The name of the server; null for this machine.</param>
    /// <param name="level">The level of the structure.</param>
    /// <param name="printer">The structure.</param>
    /// <returns>The handle of the printer; zero when the call failed.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "AddPrinterW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint AddPrinter(string? server, uint level, byte* printer);

    /// <summary>Lists the jobs of a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="first">The position of the first job to list.</param>
    /// <param name="count">The number of jobs to list.</param>
    /// <param name="level">The level of the structures.</param>
    /// <param name="buffer">The buffer for the structures.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <param name="returned">The number of structures.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "EnumJobsW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool EnumJobs(SafeHandle handle, uint first, uint count, uint level, byte* buffer, uint size, out uint needed, out uint returned);

    /// <summary>Reads a job.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="level">The level of the structure.</param>
    /// <param name="buffer">The buffer for the structure.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "GetJobW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetJob(SafeHandle handle, uint jobIdentifier, uint level, byte* buffer, uint size, out uint needed);

    /// <summary>Sends a command to a job.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="level">The level of the structure; zero for a command.</param>
    /// <param name="job">The structure; null for a command.</param>
    /// <param name="command">The command.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "SetJobW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetJob(SafeHandle handle, uint jobIdentifier, uint level, byte* job, uint command);

    /// <summary>Reads a named setting.</summary>
    /// <param name="handle">The handle of the printer or the server.</param>
    /// <param name="name">The name of the setting.</param>
    /// <param name="type">The registry type of the value.</param>
    /// <param name="data">The buffer for the value.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <returns>Zero, or an error code.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "GetPrinterDataW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial uint GetPrinterData(SafeHandle handle, string name, out uint type, byte* data, uint size, out uint needed);

    /// <summary>Writes a named setting.</summary>
    /// <param name="handle">The handle of the printer or the server.</param>
    /// <param name="name">The name of the setting.</param>
    /// <param name="type">The registry type of the value.</param>
    /// <param name="data">The value.</param>
    /// <param name="size">The size of the value.</param>
    /// <returns>Zero, or an error code.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "SetPrinterDataW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial uint SetPrinterData(SafeHandle handle, string name, uint type, byte* data, uint size);

    /// <summary>Reads the driver of a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="environment">The environment; null for the one of this process.</param>
    /// <param name="level">The level of the structure.</param>
    /// <param name="buffer">The buffer for the structure.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "GetPrinterDriverW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetPrinterDriver(SafeHandle handle, string? environment, uint level, byte* buffer, uint size, out uint needed);

    /// <summary>Asks a driver what its device can do.</summary>
    /// <param name="device">The name of the printer.</param>
    /// <param name="port">The name of the port; may be null.</param>
    /// <param name="capability">The capability to ask for.</param>
    /// <param name="output">The buffer for a list; null to ask for a count or a number.</param>
    /// <param name="devMode">The settings to ask for; may be null.</param>
    /// <returns>A count or a number; minus one when the driver does not answer.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Spooler, EntryPoint = "DeviceCapabilitiesW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int DeviceCapabilities(string device, string? port, ushort capability, byte* output, byte* devMode);

    /// <summary>Creates a device context for a printer.</summary>
    /// <param name="driver">The name of the driver; null for a printer.</param>
    /// <param name="device">The name of the printer.</param>
    /// <param name="output">Not used.</param>
    /// <param name="devMode">The settings; may be null.</param>
    /// <returns>The device context; zero when the call failed.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Gdi, EntryPoint = "CreateDCW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint CreateDeviceContext(string? driver, string device, nint output, byte* devMode);

    /// <summary>Reads a number of a device.</summary>
    /// <param name="deviceContext">The device context.</param>
    /// <param name="index">The number to read.</param>
    /// <returns>The number.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Gdi, EntryPoint = "GetDeviceCaps")]
    internal static partial int GetDeviceCapability(nint deviceContext, int index);

    /// <summary>Releases a device context.</summary>
    /// <param name="deviceContext">The device context.</param>
    /// <returns>Whether the call succeeded.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport(Gdi, EntryPoint = "DeleteDC")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DeleteDeviceContext(nint deviceContext);

    /// <summary>Starts a print job that takes an XPS document.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="jobName">The name of the job.</param>
    /// <param name="outputFileName">The file to print to; null to print to the printer.</param>
    /// <param name="progressEvent">An event that is set when the job gets its identifier and when it makes progress; may be zero.</param>
    /// <param name="completionEvent">An event that is set when the job ends; may be zero.</param>
    /// <param name="printablePagesOn">Flags that select the pages to print; null for all pages.</param>
    /// <param name="printablePagesOnCount">The number of flags.</param>
    /// <param name="xpsPrintJob">The job.</param>
    /// <param name="documentStream">The stream that takes the document.</param>
    /// <param name="printTicketStream">The stream that takes the print ticket of the job; null for no print ticket.</param>
    /// <returns>An HRESULT.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("xpsprint.dll", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial int StartXpsPrintJob(
        string printerName,
        string? jobName,
        string? outputFileName,
        nint progressEvent,
        nint completionEvent,
        byte* printablePagesOn,
        uint printablePagesOnCount,
        nint* xpsPrintJob,
        nint* documentStream,
        nint* printTicketStream);

    /// <summary>Makes the calling thread ready for COM.</summary>
    /// <param name="reserved">Not used.</param>
    /// <param name="model">The threading model.</param>
    /// <returns>An HRESULT.</returns>
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [LibraryImport("ole32.dll", EntryPoint = "CoInitializeEx")]
    internal static partial int InitializeCom(nint reserved, uint model);

    /// <summary>The PRINTER_DEFAULTS structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct PrinterDefaults
    {
        /// <summary>Gets or sets the default data type.</summary>
        internal nint DataType { get; set; }

        /// <summary>Gets or sets the default settings.</summary>
        internal nint DevMode { get; set; }

        /// <summary>Gets or sets the access to ask for.</summary>
        internal uint DesiredAccess { get; set; }
    }
}
