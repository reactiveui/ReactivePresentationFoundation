// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling.WinSpool;
using System.Runtime.InteropServices;

namespace RPF.Printing.Tests;

/// <summary>
/// Tests that the structures of the Windows spooler are read at the offsets winspool.h lays them out at. The structures are built in
/// native memory field by field, the way the spooler fills them.
/// </summary>
public sealed class WinSpoolStructuresTests
{
    /// <summary>The number of pointers at the start of a PRINTER_INFO_2 structure.</summary>
    private const int PrinterPointers = 13;

    /// <summary>The number of pointers that follow the identifier in a JOB_INFO_2 structure.</summary>
    private const int JobPointers = 12;

    /// <summary>The number of 32-bit numbers at the end of a PRINTER_INFO_2 structure.</summary>
    private const int PrinterNumbers = 8;

    /// <summary>The index of the pointer to the default settings in a PRINTER_INFO_2 structure.</summary>
    private const int DevModePointer = 7;

    /// <summary>The index of the pointer to the name of the document in a JOB_INFO_2 structure, after the identifier.</summary>
    private const int DocumentPointer = 3;

    /// <summary>The index of the pointer to the name of the user in a JOB_INFO_2 structure, after the identifier.</summary>
    private const int UserPointer = 2;

    /// <summary>The size of the public part of the test DEVMODE.</summary>
    private const short DevModeSize = 220;

    /// <summary>The size of the private part of the test DEVMODE.</summary>
    private const short DevModeExtra = 12;

    /// <summary>The offset of the size of the public part in a DEVMODE.</summary>
    private const int DevModeSizeOffset = 68;

    /// <summary>The offset of the size of the private part in a DEVMODE.</summary>
    private const int DevModeExtraOffset = 70;

    /// <summary>The identifier of the test job.</summary>
    private const int JobIdentifier = 42;

    /// <summary>The size of the test job in bytes.</summary>
    private const int JobSize = 123_456;

    /// <summary>The year the test job was submitted in.</summary>
    private const short Year = 2026;

    /// <summary>The month the test job was submitted in.</summary>
    private const short Month = 11;

    /// <summary>The day the test job was submitted on.</summary>
    private const short Day = 14;

    /// <summary>The hour the test job was submitted at.</summary>
    private const short Hour = 9;

    /// <summary>The time the test job has been printing for, in milliseconds.</summary>
    private const int PrintingTime = 2500;

    /// <summary>The number of pages of the test job that are printed.</summary>
    private const int PagesPrinted = 5;

    /// <summary>The index of the position of the job among its numbers; also the distance of some values from the end of their list.</summary>
    private const int Position = 2;

    /// <summary>The distance of the minute from the end of the fields of the time.</summary>
    private const int Minute = 3;

    /// <summary>The number of fields of a SYSTEMTIME.</summary>
    private const int TimeFields = 8;

    /// <summary>The number of pointers of a DRIVER_INFO_8 structure before the date of the driver.</summary>
    private const int DriverPointersBeforeDate = 10;

    /// <summary>The number of pointers of a DRIVER_INFO_8 structure between the version and the attributes of the driver.</summary>
    private const int DriverPointersBeforeAttributes = 8;

    /// <summary>The attribute of a driver that takes XPS documents, with another attribute.</summary>
    private const int XpsAndPackageAware = 2 | 1;

    /// <summary>The numbers of the test job in the order of the structure: status, priority, position, start time, until time, pages and size.</summary>
    private static readonly int[] JobNumbers = [(int)PrintJobStatus.Printing, 3, 1, 60, 120, 7, JobSize];

    /// <summary>The fields of the time the test job was submitted at: year, month, day of the week, day, hour, minute, second and millisecond.</summary>
    private static readonly short[] Submitted = [Year, Month, 0, Day, Hour, 30, 15, 500];

    /// <summary>Verifies a PRINTER_INFO_2 structure is read: thirteen pointers, then eight numbers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrinterInfoIsReadAtItsOffsets()
    {
        var size = (PrinterPointers * IntPtr.Size) + (PrinterNumbers * sizeof(int));
        string[] texts = ["server", "Office", "Share", "IP_10.0.0.7", "Driver", "Comment", "Location", string.Empty, "sep.sep", "winprint", "RAW", "parameters"];
        var devMode = Marshal.AllocHGlobal(DevModeSize + DevModeExtra);
        var memory = Marshal.AllocHGlobal(size);
        List<nint> strings = [];
        WinPrinterInfo info;
        try
        {
            Clear(memory, size);
            Clear(devMode, DevModeSize + DevModeExtra);
            Marshal.WriteInt16(devMode, DevModeSizeOffset, DevModeSize);
            Marshal.WriteInt16(devMode, DevModeExtraOffset, DevModeExtra);
            for (var index = 0; index < texts.Length; index++)
            {
                var text = index == DevModePointer ? devMode : Marshal.StringToHGlobalUni(texts[index]);
                strings.Add(index == DevModePointer ? 0 : text);
                Marshal.WriteIntPtr(memory, index * IntPtr.Size, text);
            }

            var numbers = PrinterPointers * IntPtr.Size;
            for (var index = 0; index < PrinterNumbers; index++)
            {
                Marshal.WriteInt32(memory, numbers + (index * sizeof(int)), index + 1);
            }

            info = WinSpoolStructures.ReadPrinter(memory);
        }
        finally
        {
            strings.ForEach(Marshal.FreeHGlobal);
            Marshal.FreeHGlobal(devMode);
            Marshal.FreeHGlobal(memory);
        }

        string[] read =
        [
            info.ServerName!, info.PrinterName, info.ShareName!, info.PortName!, info.DriverName!, info.Comment!, info.Location!,
            info.SeparatorFile!, info.PrintProcessor!, info.DataType!, info.Parameters!,
        ];
        int[] numbersRead = [(int)info.Attributes, info.Priority, info.DefaultPriority, info.StartTime, info.UntilTime, (int)info.Status, info.Jobs, info.AveragePagesPerMinute];

        await Assert.That(WinSpoolStructures.PrinterInfoSize).IsEqualTo(size);
        await Assert.That(read).IsEquivalentTo(["server", "Office", "Share", "IP_10.0.0.7", "Driver", "Comment", "Location", "sep.sep", "winprint", "RAW", "parameters"]);
        await Assert.That(numbersRead).IsEquivalentTo(Enumerable.Range(1, PrinterNumbers));
        await Assert.That(info.DevMode!.Length).IsEqualTo(DevModeSize + DevModeExtra);
    }

    /// <summary>Verifies a JOB_INFO_2 structure is read: the identifier, twelve pointers, seven numbers, the time of submission and two more numbers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task JobInfoIsReadAtItsOffsets()
    {
        // The identifier is padded to the size of a pointer.
        var numbers = IntPtr.Size + (JobPointers * IntPtr.Size);
        var time = numbers + (JobNumbers.Length * sizeof(int));
        var tail = time + (TimeFields * sizeof(short));
        var size = Align(tail + sizeof(int) + sizeof(int), IntPtr.Size);
        var memory = Marshal.AllocHGlobal(size);
        var document = Marshal.StringToHGlobalUni("Report");
        var user = Marshal.StringToHGlobalUni("chris");
        WinJobInfo info;
        try
        {
            Clear(memory, size);
            Marshal.WriteInt32(memory, 0, JobIdentifier);
            Marshal.WriteIntPtr(memory, IntPtr.Size + (UserPointer * IntPtr.Size), user);
            Marshal.WriteIntPtr(memory, IntPtr.Size + (DocumentPointer * IntPtr.Size), document);
            for (var index = 0; index < JobNumbers.Length; index++)
            {
                Marshal.WriteInt32(memory, numbers + (index * sizeof(int)), JobNumbers[index]);
            }

            for (var index = 0; index < Submitted.Length; index++)
            {
                Marshal.WriteInt16(memory, time + (index * sizeof(short)), Submitted[index]);
            }

            Marshal.WriteInt32(memory, tail, PrintingTime);
            Marshal.WriteInt32(memory, tail + sizeof(int), PagesPrinted);
            info = WinSpoolStructures.ReadJob(memory);
        }
        finally
        {
            Marshal.FreeHGlobal(document);
            Marshal.FreeHGlobal(user);
            Marshal.FreeHGlobal(memory);
        }

        var expected = new WinJobInfo(
            JobIdentifier,
            "Report",
            "chris",
            (uint)JobNumbers[0],
            JobNumbers[1],
            JobNumbers[Position],
            JobNumbers[Position + 1],
            JobNumbers[Position + Position],
            JobNumbers[^Position],
            PagesPrinted,
            JobNumbers[^1],
            new(Year, Month, Day, Hour, Submitted[^Minute], Submitted[^Position], Submitted[^1], DateTimeKind.Utc),
            PrintingTime);

        await Assert.That(WinSpoolStructures.JobInfoSize).IsEqualTo(size);
        await Assert.That(info).IsEqualTo(expected);
        await Assert.That(info.Submitted.Kind).IsEqualTo(DateTimeKind.Utc);
    }

    /// <summary>Verifies the attributes of a driver are read from a DRIVER_INFO_8 structure, behind its strings, its date and its version.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DriverAttributesAreReadAtTheirOffset()
    {
        // The version is padded to the size of a pointer; the date and the version of the driver are 64-bit numbers.
        var attributes = IntPtr.Size + (DriverPointersBeforeDate * IntPtr.Size) + sizeof(long) + sizeof(long) + (DriverPointersBeforeAttributes * IntPtr.Size);
        var size = Align(attributes + sizeof(int), IntPtr.Size) + IntPtr.Size + sizeof(long) + sizeof(long);
        var memory = Marshal.AllocHGlobal(size);
        bool xps;
        bool plain;
        try
        {
            Clear(memory, size);
            plain = WinSpoolStructures.IsXpsDriver(memory);
            Marshal.WriteInt32(memory, attributes, XpsAndPackageAware);
            xps = WinSpoolStructures.IsXpsDriver(memory);
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }

        await Assert.That(plain).IsFalse();
        await Assert.That(xps).IsTrue();
    }

    /// <summary>Rounds a size up to a multiple of an alignment.</summary>
    /// <param name="size">The size.</param>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The aligned size.</returns>
    private static int Align(int size, int alignment) => (size + alignment - 1) / alignment * alignment;

    /// <summary>Fills native memory with zeros.</summary>
    /// <param name="memory">The address.</param>
    /// <param name="size">The number of bytes.</param>
    private static void Clear(nint memory, int size)
    {
        for (var offset = 0; offset < size; offset++)
        {
            Marshal.WriteByte(memory, offset, 0);
        }
    }
}
