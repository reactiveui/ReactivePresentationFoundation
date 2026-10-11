// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace System.Printing.Spooling.WinSpool;

/// <summary>Calls the Windows spooler.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class WinSpoolNative : IWinSpoolApi
{
    /// <summary>The level of the PRINTER_INFO_2 and the JOB_INFO_2 structure.</summary>
    private const uint InfoLevel = 2;

    /// <summary>The level of the DRIVER_INFO_8 structure.</summary>
    private const uint DriverLevel = 8;

    /// <summary>The error of a call that names nothing that exists, such as a default printer when there is none.</summary>
    private const int ErrorFileNotFound = 2;

    /// <summary>The error of a call whose buffer is too small, which is how the spooler tells the size it needs.</summary>
    private const int ErrorInsufficientBuffer = 122;

    /// <summary>The error of a setting whose value does not fit the buffer.</summary>
    private const uint ErrorMoreData = 234;

    /// <summary>The registry type of a string.</summary>
    private const uint RegistryText = 1;

    /// <summary>The registry type of a 32-bit number.</summary>
    private const uint RegistryNumber = 4;

    /// <summary>The capability that lists the paper codes.</summary>
    private const ushort PapersCapability = 2;

    /// <summary>The capability that lists the paper sizes.</summary>
    private const ushort PaperSizesCapability = 3;

    /// <summary>The capability that tells whether the device prints on both sides.</summary>
    private const ushort DuplexCapability = 7;

    /// <summary>The capability that lists the resolutions.</summary>
    private const ushort ResolutionsCapability = 13;

    /// <summary>The capability that lists the paper names.</summary>
    private const ushort PaperNamesCapability = 16;

    /// <summary>The capability that tells the angle landscape pages are turned by; zero for a device without landscape.</summary>
    private const ushort OrientationCapability = 17;

    /// <summary>The capability that tells the largest number of copies.</summary>
    private const ushort CopiesCapability = 18;

    /// <summary>The capability that tells whether the device collates.</summary>
    private const ushort CollateCapability = 22;

    /// <summary>The capability that tells whether the device prints in color.</summary>
    private const ushort ColorCapability = 32;

    /// <summary>The number of characters of a paper name.</summary>
    private const int PaperNameLength = 64;

    /// <summary>The device number of the printable width in device units.</summary>
    private const int HorizontalResolutionIndex = 8;

    /// <summary>The device number of the printable height in device units.</summary>
    private const int VerticalResolutionIndex = 10;

    /// <summary>The device number of the device units per inch across the page.</summary>
    private const int PixelsPerInchXIndex = 88;

    /// <summary>The device number of the device units per inch down the page.</summary>
    private const int PixelsPerInchYIndex = 90;

    /// <summary>The device number of the width of the sheet in device units.</summary>
    private const int PhysicalWidthIndex = 110;

    /// <summary>The device number of the height of the sheet in device units.</summary>
    private const int PhysicalHeightIndex = 111;

    /// <summary>The device number of the unprintable margin at the left edge in device units.</summary>
    private const int PhysicalOffsetXIndex = 112;

    /// <summary>The device number of the unprintable margin at the upper edge in device units.</summary>
    private const int PhysicalOffsetYIndex = 113;

    /// <summary>The number of microns in an inch.</summary>
    private const int MicronsPerInch = 25_400;

    /// <summary>A call that fills a buffer and tells the size it needs.</summary>
    /// <param name="buffer">The buffer; null to ask for the size.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <returns>Whether the call succeeded.</returns>
    private delegate bool Fill(byte* buffer, uint size, out uint needed);

    /// <summary>A call that fills a buffer with structures and tells the size it needs.</summary>
    /// <param name="buffer">The buffer; null to ask for the size.</param>
    /// <param name="size">The size of the buffer.</param>
    /// <param name="needed">The size needed.</param>
    /// <param name="returned">The number of structures.</param>
    /// <returns>Whether the call succeeded.</returns>
    private delegate bool FillList(byte* buffer, uint size, out uint needed, out uint returned);

    /// <inheritdoc/>
    public string? GetDefaultPrinter()
    {
        uint size = 0;
        if (!NativeMethods.GetDefaultPrinter(null, ref size) && Marshal.GetLastPInvokeError() == ErrorFileNotFound)
        {
            return null;
        }

        var name = new char[Math.Max(1, size)];
        fixed (char* buffer = name)
        {
            return NativeMethods.GetDefaultPrinter(buffer, ref size) ? new(buffer) : throw LastError();
        }
    }

    /// <inheritdoc/>
    public void SetDefaultPrinter(string name) => Check(NativeMethods.SetDefaultPrinter(name));

    /// <inheritdoc/>
    public void AddPrinterConnection(string path) => Check(NativeMethods.AddPrinterConnection(path));

    /// <inheritdoc/>
    public void DeletePrinterConnection(string path) => Check(NativeMethods.DeletePrinterConnection(path));

    /// <inheritdoc/>
    public SafeHandle OpenPrinter(string? name, uint desiredAccess)
    {
        var defaults = new NativeMethods.PrinterDefaults { DesiredAccess = desiredAccess };
        return NativeMethods.OpenPrinter(name, out var handle, desiredAccess == 0 ? null : &defaults) ? new PrinterHandle(handle) : throw LastError();
    }

    /// <inheritdoc/>
    public IReadOnlyList<WinPrinterInfo> EnumPrinters(uint flags, string? server) =>
        ReadList(
            (byte* buffer, uint size, out uint needed, out uint returned) => NativeMethods.EnumPrinters(flags, server, InfoLevel, buffer, size, out needed, out returned),
            WinSpoolStructures.PrinterInfoSize,
            WinSpoolStructures.ReadPrinter);

    /// <inheritdoc/>
    public WinPrinterInfo GetPrinter(SafeHandle handle) =>
        Read((byte* buffer, uint size, out uint needed) => NativeMethods.GetPrinter(handle, InfoLevel, buffer, size, out needed), WinSpoolStructures.ReadPrinter);

    /// <inheritdoc/>
    public void SetPrinter(SafeHandle handle, WinPrinterInfo info) =>
        WithPrinter(info, address => NativeMethods.SetPrinter(handle, InfoLevel, (byte*)address, 0));

    /// <inheritdoc/>
    public void ControlPrinter(SafeHandle handle, uint command) => Check(NativeMethods.SetPrinter(handle, 0, null, command));

    /// <inheritdoc/>
    public void DeletePrinter(SafeHandle handle) => Check(NativeMethods.DeletePrinter(handle));

    /// <inheritdoc/>
    public void AddPrinter(string? server, WinPrinterInfo info) =>
        WithPrinter(info, address =>
        {
            var added = NativeMethods.AddPrinter(server, InfoLevel, (byte*)address);
            if (added == 0)
            {
                return false;
            }

            using var handle = new PrinterHandle(added);
            return true;
        });

    /// <inheritdoc/>
    public IReadOnlyList<WinJobInfo> EnumJobs(SafeHandle handle) =>
        ReadList(
            (byte* buffer, uint size, out uint needed, out uint returned) => NativeMethods.EnumJobs(handle, 0, int.MaxValue, InfoLevel, buffer, size, out needed, out returned),
            WinSpoolStructures.JobInfoSize,
            WinSpoolStructures.ReadJob);

    /// <inheritdoc/>
    public WinJobInfo GetJob(SafeHandle handle, int jobIdentifier) =>
        Read((byte* buffer, uint size, out uint needed) => NativeMethods.GetJob(handle, (uint)jobIdentifier, InfoLevel, buffer, size, out needed), WinSpoolStructures.ReadJob);

    /// <inheritdoc/>
    public void ControlJob(SafeHandle handle, int jobIdentifier, uint command) => Check(NativeMethods.SetJob(handle, (uint)jobIdentifier, 0, null, command));

    /// <inheritdoc/>
    public object? GetPrinterData(SafeHandle handle, string name)
    {
        var error = NativeMethods.GetPrinterData(handle, name, out _, null, 0, out var needed);
        if (error == ErrorFileNotFound)
        {
            return null;
        }

        if (error is not 0 and not ErrorMoreData || needed == 0)
        {
            throw new Win32Exception((int)(error == 0 ? ErrorFileNotFound : error));
        }

        var data = (byte*)NativeMemory.AllocZeroed(needed + sizeof(char));
        try
        {
            error = NativeMethods.GetPrinterData(handle, name, out var type, data, needed, out _);
            if (error != 0)
            {
                throw new Win32Exception((int)error);
            }

            if (type == RegistryText)
            {
                return new string((char*)data);
            }

            return type == RegistryNumber && needed >= sizeof(int) ? *(int*)data : null;
        }
        finally
        {
            NativeMemory.Free(data);
        }
    }

    /// <inheritdoc/>
    public void SetPrinterData(SafeHandle handle, string name, object value)
    {
        uint error;
        if (value is string text)
        {
            fixed (char* data = text)
            {
                error = NativeMethods.SetPrinterData(handle, name, RegistryText, (byte*)data, (uint)((text.Length + 1) * sizeof(char)));
            }
        }
        else
        {
            var number = value is int stored ? stored : throw new Win32Exception(PrintSpoolerError.InvalidParameter);
            error = NativeMethods.SetPrinterData(handle, name, RegistryNumber, (byte*)&number, sizeof(int));
        }

        if (error == 0)
        {
            return;
        }

        throw new Win32Exception((int)error);
    }

    /// <inheritdoc/>
    public bool IsXpsDriver(SafeHandle handle)
    {
        try
        {
            return Read(
                (byte* buffer, uint size, out uint needed) => NativeMethods.GetPrinterDriver(handle, null, DriverLevel, buffer, size, out needed),
                WinSpoolStructures.IsXpsDriver);
        }
        catch (Win32Exception)
        {
            // A spooler that cannot describe the driver this way has no XPS driver to describe.
            return false;
        }
    }

    /// <inheritdoc/>
    public WinDeviceCapabilities GetDeviceCapabilities(string printerName, string? portName, byte[]? devMode)
    {
        fixed (byte* settings = devMode)
        {
            return new(
                ReadPapers(printerName, portName, settings),
                ReadResolutions(printerName, portName, settings),
                NativeMethods.DeviceCapabilities(printerName, portName, DuplexCapability, null, settings) > 0,
                NativeMethods.DeviceCapabilities(printerName, portName, ColorCapability, null, settings) > 0,
                NativeMethods.DeviceCapabilities(printerName, portName, CollateCapability, null, settings) > 0,
                NativeMethods.DeviceCapabilities(printerName, portName, OrientationCapability, null, settings) > 0,
                Math.Max(1, NativeMethods.DeviceCapabilities(printerName, portName, CopiesCapability, null, settings)),
                ReadMargins(printerName, settings));
        }
    }

    /// <inheritdoc/>
    public IWinSpoolDocument StartXpsDocument(string printerName, string jobName, ReadOnlySpan<byte> printTicket) =>
        new WinSpoolXpsDocument(printerName, jobName, printTicket);

    /// <summary>Creates the exception for the error of the last call.</summary>
    /// <returns>The exception.</returns>
    private static Win32Exception LastError() => new(Marshal.GetLastPInvokeError());

    /// <summary>Throws for a call that failed.</summary>
    /// <param name="succeeded">Whether the call succeeded.</param>
    /// <exception cref="Win32Exception">The call failed.</exception>
    private static void Check(bool succeeded)
    {
        if (succeeded)
        {
            return;
        }

        throw LastError();
    }

    /// <summary>Calls a function that fills a buffer with one structure, and reads the structure.</summary>
    /// <typeparam name="T">The type of the value read.</typeparam>
    /// <param name="fill">The function.</param>
    /// <param name="read">Reads the structure at an address.</param>
    /// <returns>The value.</returns>
    /// <exception cref="Win32Exception">The function failed.</exception>
    private static T Read<T>(Fill fill, Func<nint, T> read)
    {
        if (fill(null, 0, out var needed) || Marshal.GetLastPInvokeError() != ErrorInsufficientBuffer || needed == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError() is var error and not 0 and not ErrorInsufficientBuffer ? error : PrintSpoolerError.InvalidParameter);
        }

        var buffer = (byte*)NativeMemory.AllocZeroed(needed);
        try
        {
            return fill(buffer, needed, out _) ? read((nint)buffer) : throw LastError();
        }
        finally
        {
            NativeMemory.Free(buffer);
        }
    }

    /// <summary>Calls a function that fills a buffer with structures, and reads them.</summary>
    /// <typeparam name="T">The type of the values read.</typeparam>
    /// <param name="fill">The function.</param>
    /// <param name="structureSize">The size of a structure.</param>
    /// <param name="read">Reads the structure at an address.</param>
    /// <returns>The values; empty when the function has nothing to list.</returns>
    /// <exception cref="Win32Exception">The function failed.</exception>
    private static List<T> ReadList<T>(FillList fill, int structureSize, Func<nint, T> read)
    {
        List<T> values = [];

        // A call that succeeds without a buffer has nothing to list; one that needs a buffer says so with its error.
        if (fill(null, 0, out var needed, out _))
        {
            return values;
        }

        if (Marshal.GetLastPInvokeError() != ErrorInsufficientBuffer || needed == 0)
        {
            throw LastError();
        }

        var buffer = (byte*)NativeMemory.AllocZeroed(needed);
        try
        {
            if (!fill(buffer, needed, out _, out var returned))
            {
                throw LastError();
            }

            for (var index = 0; index < returned; index++)
            {
                values.Add(read((nint)(buffer + (index * structureSize))));
            }

            return values;
        }
        finally
        {
            NativeMemory.Free(buffer);
        }
    }

    /// <summary>Lays the values of a printer out as a PRINTER_INFO_2 structure and calls a function with it.</summary>
    /// <param name="info">The values.</param>
    /// <param name="call">The function, which gets the address of the structure and tells whether it succeeded.</param>
    /// <exception cref="Win32Exception">The function failed.</exception>
    private static void WithPrinter(WinPrinterInfo info, Func<nint, bool> call)
    {
        List<nint> allocations = [];
        var native = (WinSpoolStructures.PrinterInfo2*)NativeMemory.AllocZeroed((nuint)WinSpoolStructures.PrinterInfoSize);
        try
        {
            native->ServerName = Text(allocations, info.ServerName);
            native->PrinterName = Text(allocations, info.PrinterName);
            native->ShareName = Text(allocations, info.ShareName);
            native->PortName = Text(allocations, info.PortName);
            native->DriverName = Text(allocations, info.DriverName);
            native->Comment = Text(allocations, info.Comment);
            native->Location = Text(allocations, info.Location);
            native->SeparatorFile = Text(allocations, info.SeparatorFile);
            native->PrintProcessor = Text(allocations, info.PrintProcessor);
            native->DataType = Text(allocations, info.DataType);
            native->Parameters = Text(allocations, info.Parameters);
            native->Attributes = info.Attributes;
            native->Priority = (uint)info.Priority;
            native->DefaultPriority = (uint)info.DefaultPriority;
            native->StartTime = (uint)info.StartTime;
            native->UntilTime = (uint)info.UntilTime;
            fixed (byte* devMode = info.DevMode)
            {
                native->DevMode = (nint)devMode;
                Check(call((nint)native));
            }
        }
        finally
        {
            foreach (var allocation in allocations)
            {
                Marshal.FreeHGlobal(allocation);
            }

            NativeMemory.Free(native);
        }
    }

    /// <summary>Copies a string to memory the spooler can read.</summary>
    /// <param name="allocations">The copies made so far, which the caller frees.</param>
    /// <param name="text">The string; may be null.</param>
    /// <returns>The address of the copy; zero for no string.</returns>
    private static nint Text(List<nint> allocations, string? text)
    {
        if (text is null)
        {
            return 0;
        }

        var copy = Marshal.StringToHGlobalUni(text);
        allocations.Add(copy);
        return copy;
    }

    /// <summary>Reads the paper sizes of a device.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="portName">The name of its port.</param>
    /// <param name="settings">The settings to ask for; may be null.</param>
    /// <returns>The paper sizes.</returns>
    private static List<(short Code, string Name, int Width, int Height)> ReadPapers(string printerName, string? portName, byte* settings)
    {
        List<(short Code, string Name, int Width, int Height)> papers = [];
        var count = NativeMethods.DeviceCapabilities(printerName, portName, PapersCapability, null, settings);
        if (count <= 0
            || NativeMethods.DeviceCapabilities(printerName, portName, PaperSizesCapability, null, settings) != count
            || NativeMethods.DeviceCapabilities(printerName, portName, PaperNamesCapability, null, settings) != count)
        {
            return papers;
        }

        var codes = new short[count];
        var sizes = new int[count + count];
        var names = new char[count * PaperNameLength];
        fixed (short* codeBuffer = codes)
        {
            _ = NativeMethods.DeviceCapabilities(printerName, portName, PapersCapability, (byte*)codeBuffer, settings);
        }

        fixed (int* sizeBuffer = sizes)
        {
            _ = NativeMethods.DeviceCapabilities(printerName, portName, PaperSizesCapability, (byte*)sizeBuffer, settings);
        }

        fixed (char* nameBuffer = names)
        {
            _ = NativeMethods.DeviceCapabilities(printerName, portName, PaperNamesCapability, (byte*)nameBuffer, settings);
        }

        for (var index = 0; index < count; index++)
        {
            var name = names.AsSpan(index * PaperNameLength, PaperNameLength);
            var end = name.IndexOf('\0');
            papers.Add((codes[index], new(end < 0 ? name : name[..end]), sizes[index + index], sizes[index + index + 1]));
        }

        return papers;
    }

    /// <summary>Reads the resolutions of a device.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="portName">The name of its port.</param>
    /// <param name="settings">The settings to ask for; may be null.</param>
    /// <returns>The resolutions in dots per inch.</returns>
    private static List<(int X, int Y)> ReadResolutions(string printerName, string? portName, byte* settings)
    {
        List<(int X, int Y)> resolutions = [];
        var count = NativeMethods.DeviceCapabilities(printerName, portName, ResolutionsCapability, null, settings);
        if (count <= 0)
        {
            return resolutions;
        }

        var values = new int[count + count];
        fixed (int* buffer = values)
        {
            _ = NativeMethods.DeviceCapabilities(printerName, portName, ResolutionsCapability, (byte*)buffer, settings);
        }

        for (var index = 0; index < count; index++)
        {
            resolutions.Add((values[index + index], values[index + index + 1]));
        }

        return resolutions;
    }

    /// <summary>Reads the unprintable margins of the default paper of a device.</summary>
    /// <param name="printerName">The name of the printer.</param>
    /// <param name="settings">The settings to ask for; may be null.</param>
    /// <returns>The margins in microns; none when the device cannot be asked.</returns>
    private static (int Left, int Top, int Right, int Bottom) ReadMargins(string printerName, byte* settings)
    {
        var device = NativeMethods.CreateDeviceContext("WINSPOOL", printerName, 0, settings);
        if (device == 0)
        {
            return default;
        }

        try
        {
            var across = NativeMethods.GetDeviceCapability(device, PixelsPerInchXIndex);
            var down = NativeMethods.GetDeviceCapability(device, PixelsPerInchYIndex);
            if (across <= 0 || down <= 0)
            {
                return default;
            }

            var left = NativeMethods.GetDeviceCapability(device, PhysicalOffsetXIndex);
            var top = NativeMethods.GetDeviceCapability(device, PhysicalOffsetYIndex);
            var right = NativeMethods.GetDeviceCapability(device, PhysicalWidthIndex) - left - NativeMethods.GetDeviceCapability(device, HorizontalResolutionIndex);
            var bottom = NativeMethods.GetDeviceCapability(device, PhysicalHeightIndex) - top - NativeMethods.GetDeviceCapability(device, VerticalResolutionIndex);
            return (Microns(left, across), Microns(top, down), Microns(right, across), Microns(bottom, down));
        }
        finally
        {
            _ = NativeMethods.DeleteDeviceContext(device);
        }
    }

    /// <summary>Converts a length in device units to microns.</summary>
    /// <param name="length">The length; a negative one counts as none.</param>
    /// <param name="unitsPerInch">The number of device units in an inch.</param>
    /// <returns>The length in microns.</returns>
    private static int Microns(int length, int unitsPerInch) => (int)(Math.Max(0, length) * (long)MicronsPerInch / unitsPerInch);

    /// <summary>A handle of the spooler, which is closed with the handle.</summary>
    private sealed class PrinterHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="PrinterHandle"/> class.</summary>
        /// <param name="printer">The handle of the spooler.</param>
        internal PrinterHandle(nint printer)
            : base(true) => SetHandle(printer);

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => NativeMethods.ClosePrinter(handle);
    }
}
