// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace System.Printing.Spooling.WinSpool;

/// <summary>
/// The functions of the Windows spooler the print system uses, with managed values in place of the structures of the spooler. Every
/// member throws <see cref="Win32Exception"/> with the error of the spooler when the spooler refuses.
/// </summary>
internal interface IWinSpoolApi
{
    /// <summary>Gets the name of the default printer of the user.</summary>
    /// <returns>The name; null when the user has no default printer.</returns>
    string? GetDefaultPrinter();

    /// <summary>Makes a printer the default printer of the user.</summary>
    /// <param name="name">The name of the printer.</param>
    void SetDefaultPrinter(string name);

    /// <summary>Connects the user to a printer of another machine.</summary>
    /// <param name="path">The path of the printer, such as \\server\printer.</param>
    void AddPrinterConnection(string path);

    /// <summary>Removes the connection of the user to a printer of another machine.</summary>
    /// <param name="path">The path of the printer.</param>
    void DeletePrinterConnection(string path);

    /// <summary>Opens a printer or a print server.</summary>
    /// <param name="name">The name of the printer or of the server; null for the server of this machine.</param>
    /// <param name="desiredAccess">The access rights to ask for; zero for the rights the user has by default.</param>
    /// <returns>The handle, which the caller disposes.</returns>
    SafeHandle OpenPrinter(string? name, uint desiredAccess);

    /// <summary>Lists printers.</summary>
    /// <param name="flags">The PRINTER_ENUM flags that select the printers.</param>
    /// <param name="server">The name of the server for PRINTER_ENUM_NAME; null otherwise.</param>
    /// <returns>The printers.</returns>
    IReadOnlyList<WinPrinterInfo> EnumPrinters(uint flags, string? server);

    /// <summary>Reads the values of a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <returns>The values.</returns>
    WinPrinterInfo GetPrinter(SafeHandle handle);

    /// <summary>Writes the values of a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="info">The values.</param>
    void SetPrinter(SafeHandle handle, WinPrinterInfo info);

    /// <summary>Pauses, resumes or purges a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="command">The PRINTER_CONTROL command.</param>
    void ControlPrinter(SafeHandle handle, uint command);

    /// <summary>Removes a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    void DeletePrinter(SafeHandle handle);

    /// <summary>Installs a printer.</summary>
    /// <param name="server">The name of the server; null for this machine.</param>
    /// <param name="info">The values of the printer.</param>
    void AddPrinter(string? server, WinPrinterInfo info);

    /// <summary>Lists the jobs of a printer.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <returns>The jobs, in the order of the queue.</returns>
    IReadOnlyList<WinJobInfo> EnumJobs(SafeHandle handle);

    /// <summary>Reads the values of a job.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <returns>The values.</returns>
    WinJobInfo GetJob(SafeHandle handle, int jobIdentifier);

    /// <summary>Pauses, resumes, cancels or restarts a job.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <param name="jobIdentifier">The identifier of the job.</param>
    /// <param name="command">The JOB_CONTROL command.</param>
    void ControlJob(SafeHandle handle, int jobIdentifier, uint command);

    /// <summary>Reads a named setting of a print server or a printer.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="name">The name of the setting.</param>
    /// <returns>A string or an integer; null when the setting does not exist.</returns>
    object? GetPrinterData(SafeHandle handle, string name);

    /// <summary>Writes a named setting of a print server or a printer.</summary>
    /// <param name="handle">The handle.</param>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">A string or an integer.</param>
    void SetPrinterData(SafeHandle handle, string name, object value);

    /// <summary>Determines whether the driver of a printer takes XPS documents without conversion.</summary>
    /// <param name="handle">The handle of the printer.</param>
    /// <returns>Whether the driver is an XPS driver.</returns>
    bool IsXpsDriver(SafeHandle handle);

    /// <summary>Asks the driver of a printer what its device can do.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="portName">The name of its port.</param>
    /// <param name="devMode">The default settings of the printer; may be null.</param>
    /// <returns>The capabilities.</returns>
    WinDeviceCapabilities GetDeviceCapabilities(string printerName, string? portName, byte[]? devMode);

    /// <summary>Starts sending an XPS document to a printer. Windows converts the document for a printer whose driver takes none.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="jobName">The name of the job.</param>
    /// <param name="printTicket">The print ticket of the job as XML; empty for none.</param>
    /// <returns>The document.</returns>
    IWinSpoolDocument StartXpsDocument(string printerName, string jobName, ReadOnlySpan<byte> printTicket);
}
