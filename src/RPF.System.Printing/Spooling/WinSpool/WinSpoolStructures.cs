// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Printing.Spooling.WinSpool;

/// <summary>Reads the structures the Windows spooler returns. The layouts follow winspool.h.</summary>
internal static unsafe class WinSpoolStructures
{
    /// <summary>The offset of the size of the public part in a DEVMODE.</summary>
    private const int DevModeSizeOffset = 68;

    /// <summary>The offset of the size of the private part in a DEVMODE.</summary>
    private const int DevModeExtraOffset = 70;

    /// <summary>The driver attribute of a driver that takes XPS documents.</summary>
    private const uint XpsDriverAttribute = 2;

    /// <summary>Gets the size of a PRINTER_INFO_2 structure.</summary>
    internal static int PrinterInfoSize => sizeof(PrinterInfo2);

    /// <summary>Gets the size of a JOB_INFO_2 structure.</summary>
    internal static int JobInfoSize => sizeof(JobInfo2);

    /// <summary>Reads a PRINTER_INFO_2 structure.</summary>
    /// <param name="address">The address of the structure.</param>
    /// <returns>The values of the printer.</returns>
    internal static WinPrinterInfo ReadPrinter(nint address)
    {
        var info = (PrinterInfo2*)address;
        return new(
            Text(info->ServerName),
            Text(info->PrinterName) ?? string.Empty,
            Text(info->ShareName),
            Text(info->PortName),
            Text(info->DriverName),
            Text(info->Comment),
            Text(info->Location),
            ReadDevMode((byte*)info->DevMode),
            Text(info->SeparatorFile),
            Text(info->PrintProcessor),
            Text(info->DataType),
            Text(info->Parameters),
            info->Attributes,
            (int)info->Priority,
            (int)info->DefaultPriority,
            (int)info->StartTime,
            (int)info->UntilTime,
            info->Status,
            (int)info->Jobs,
            (int)info->AveragePagesPerMinute);
    }

    /// <summary>Reads a JOB_INFO_2 structure.</summary>
    /// <param name="address">The address of the structure.</param>
    /// <returns>The values of the job.</returns>
    internal static WinJobInfo ReadJob(nint address)
    {
        var info = (JobInfo2*)address;
        return new(
            (int)info->JobIdentifier,
            Text(info->Document),
            Text(info->UserName),
            info->Status,
            (int)info->Priority,
            (int)info->Position,
            (int)info->StartTime,
            (int)info->UntilTime,
            (int)info->TotalPages,
            (int)info->PagesPrinted,
            (int)info->Size,
            ReadTime(info->Submitted),
            (int)info->Time);
    }

    /// <summary>Determines whether a DRIVER_INFO_8 structure describes a driver that takes XPS documents.</summary>
    /// <param name="address">The address of the structure.</param>
    /// <returns>Whether the driver is an XPS driver.</returns>
    internal static bool IsXpsDriver(nint address) => (((DriverInfo8*)address)->PrinterDriverAttributes & XpsDriverAttribute) != 0;

    /// <summary>Copies a DEVMODE, with the private part the driver appended to it.</summary>
    /// <param name="devMode">The address of the DEVMODE; may be null.</param>
    /// <returns>The bytes; null for no DEVMODE.</returns>
    internal static byte[]? ReadDevMode(byte* devMode)
    {
        if (devMode is null)
        {
            return null;
        }

        var size = *(ushort*)(devMode + DevModeSizeOffset) + *(ushort*)(devMode + DevModeExtraOffset);
        return size == 0 ? null : new ReadOnlySpan<byte>(devMode, size).ToArray();
    }

    /// <summary>Reads a string of the spooler.</summary>
    /// <param name="text">The address of the string; may be null.</param>
    /// <returns>The string; null for no string.</returns>
    private static string? Text(nint text) => text == 0 ? null : new string((char*)text);

    /// <summary>Reads a time of the spooler, which is in universal time.</summary>
    /// <param name="time">The time.</param>
    /// <returns>The time; the smallest time for a time the calendar does not have.</returns>
    private static DateTime ReadTime(SystemTime time)
    {
        try
        {
            return new(time.Year, time.Month, time.Day, time.Hour, time.Minute, time.Second, time.Milliseconds, DateTimeKind.Utc);
        }
        catch (ArgumentOutOfRangeException)
        {
            return DateTime.MinValue;
        }
    }

    /// <summary>The PRINTER_INFO_2 structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct PrinterInfo2
    {
        /// <summary>Gets or sets the name of the server.</summary>
        internal nint ServerName { get; set; }

        /// <summary>Gets or sets the name of the printer.</summary>
        internal nint PrinterName { get; set; }

        /// <summary>Gets or sets the share name.</summary>
        internal nint ShareName { get; set; }

        /// <summary>Gets or sets the names of the ports.</summary>
        internal nint PortName { get; set; }

        /// <summary>Gets or sets the name of the driver.</summary>
        internal nint DriverName { get; set; }

        /// <summary>Gets or sets the comment.</summary>
        internal nint Comment { get; set; }

        /// <summary>Gets or sets the location.</summary>
        internal nint Location { get; set; }

        /// <summary>Gets or sets the default settings.</summary>
        internal nint DevMode { get; set; }

        /// <summary>Gets or sets the separator file.</summary>
        internal nint SeparatorFile { get; set; }

        /// <summary>Gets or sets the name of the print processor.</summary>
        internal nint PrintProcessor { get; set; }

        /// <summary>Gets or sets the default data type.</summary>
        internal nint DataType { get; set; }

        /// <summary>Gets or sets the default parameters of the print processor.</summary>
        internal nint Parameters { get; set; }

        /// <summary>Gets or sets the security descriptor.</summary>
        internal nint SecurityDescriptor { get; set; }

        /// <summary>Gets or sets the attributes.</summary>
        internal uint Attributes { get; set; }

        /// <summary>Gets or sets the priority.</summary>
        internal uint Priority { get; set; }

        /// <summary>Gets or sets the default priority of jobs.</summary>
        internal uint DefaultPriority { get; set; }

        /// <summary>Gets or sets the first minute of the day the printer prints at.</summary>
        internal uint StartTime { get; set; }

        /// <summary>Gets or sets the last minute of the day the printer prints at.</summary>
        internal uint UntilTime { get; set; }

        /// <summary>Gets or sets the status.</summary>
        internal uint Status { get; set; }

        /// <summary>Gets or sets the number of jobs.</summary>
        internal uint Jobs { get; set; }

        /// <summary>Gets or sets the average number of pages per minute.</summary>
        internal uint AveragePagesPerMinute { get; set; }
    }

    /// <summary>The SYSTEMTIME structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct SystemTime
    {
        /// <summary>Gets or sets the year.</summary>
        internal ushort Year { get; set; }

        /// <summary>Gets or sets the month, from one.</summary>
        internal ushort Month { get; set; }

        /// <summary>Gets or sets the day of the week.</summary>
        internal ushort DayOfWeek { get; set; }

        /// <summary>Gets or sets the day of the month.</summary>
        internal ushort Day { get; set; }

        /// <summary>Gets or sets the hour.</summary>
        internal ushort Hour { get; set; }

        /// <summary>Gets or sets the minute.</summary>
        internal ushort Minute { get; set; }

        /// <summary>Gets or sets the second.</summary>
        internal ushort Second { get; set; }

        /// <summary>Gets or sets the millisecond.</summary>
        internal ushort Milliseconds { get; set; }
    }

    /// <summary>The JOB_INFO_2 structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct JobInfo2
    {
        /// <summary>Gets or sets the identifier of the job.</summary>
        internal uint JobIdentifier { get; set; }

        /// <summary>Gets or sets the name of the printer.</summary>
        internal nint PrinterName { get; set; }

        /// <summary>Gets or sets the name of the machine that created the job.</summary>
        internal nint MachineName { get; set; }

        /// <summary>Gets or sets the name of the user who owns the job.</summary>
        internal nint UserName { get; set; }

        /// <summary>Gets or sets the name of the document.</summary>
        internal nint Document { get; set; }

        /// <summary>Gets or sets the name of the user to notify.</summary>
        internal nint NotifyName { get; set; }

        /// <summary>Gets or sets the data type.</summary>
        internal nint DataType { get; set; }

        /// <summary>Gets or sets the name of the print processor.</summary>
        internal nint PrintProcessor { get; set; }

        /// <summary>Gets or sets the parameters of the print processor.</summary>
        internal nint Parameters { get; set; }

        /// <summary>Gets or sets the name of the driver.</summary>
        internal nint DriverName { get; set; }

        /// <summary>Gets or sets the settings of the job.</summary>
        internal nint DevMode { get; set; }

        /// <summary>Gets or sets the status as text.</summary>
        internal nint StatusText { get; set; }

        /// <summary>Gets or sets the security descriptor.</summary>
        internal nint SecurityDescriptor { get; set; }

        /// <summary>Gets or sets the status.</summary>
        internal uint Status { get; set; }

        /// <summary>Gets or sets the priority.</summary>
        internal uint Priority { get; set; }

        /// <summary>Gets or sets the position in the queue.</summary>
        internal uint Position { get; set; }

        /// <summary>Gets or sets the first minute of the day the job may print at.</summary>
        internal uint StartTime { get; set; }

        /// <summary>Gets or sets the last minute of the day the job may print at.</summary>
        internal uint UntilTime { get; set; }

        /// <summary>Gets or sets the number of pages.</summary>
        internal uint TotalPages { get; set; }

        /// <summary>Gets or sets the size in bytes.</summary>
        internal uint Size { get; set; }

        /// <summary>Gets or sets the time the job was submitted.</summary>
        internal SystemTime Submitted { get; set; }

        /// <summary>Gets or sets the time the job has been printing for, in milliseconds.</summary>
        internal uint Time { get; set; }

        /// <summary>Gets or sets the number of pages printed.</summary>
        internal uint PagesPrinted { get; set; }
    }

    /// <summary>The DRIVER_INFO_8 structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal record struct DriverInfo8
    {
        /// <summary>Gets or sets the version of the driver model.</summary>
        internal uint Version { get; set; }

        /// <summary>Gets or sets the name of the driver.</summary>
        internal nint Name { get; set; }

        /// <summary>Gets or sets the environment the driver was written for.</summary>
        internal nint Environment { get; set; }

        /// <summary>Gets or sets the path of the driver file.</summary>
        internal nint DriverPath { get; set; }

        /// <summary>Gets or sets the path of the data file.</summary>
        internal nint DataFile { get; set; }

        /// <summary>Gets or sets the path of the configuration file.</summary>
        internal nint ConfigFile { get; set; }

        /// <summary>Gets or sets the path of the help file.</summary>
        internal nint HelpFile { get; set; }

        /// <summary>Gets or sets the files the driver depends on.</summary>
        internal nint DependentFiles { get; set; }

        /// <summary>Gets or sets the name of the language monitor.</summary>
        internal nint MonitorName { get; set; }

        /// <summary>Gets or sets the default data type.</summary>
        internal nint DefaultDataType { get; set; }

        /// <summary>Gets or sets the previous names of the driver.</summary>
        internal nint PreviousNames { get; set; }

        /// <summary>Gets or sets the date of the driver.</summary>
        internal long DriverDate { get; set; }

        /// <summary>Gets or sets the version of the driver.</summary>
        internal ulong DriverVersion { get; set; }

        /// <summary>Gets or sets the name of the manufacturer.</summary>
        internal nint ManufacturerName { get; set; }

        /// <summary>Gets or sets the address of the manufacturer on the web.</summary>
        internal nint OemUrl { get; set; }

        /// <summary>Gets or sets the hardware identifier.</summary>
        internal nint HardwareId { get; set; }

        /// <summary>Gets or sets the name of the provider.</summary>
        internal nint Provider { get; set; }

        /// <summary>Gets or sets the name of the print processor.</summary>
        internal nint PrintProcessor { get; set; }

        /// <summary>Gets or sets the vendor setup.</summary>
        internal nint VendorSetup { get; set; }

        /// <summary>Gets or sets the color profiles.</summary>
        internal nint ColorProfiles { get; set; }

        /// <summary>Gets or sets the path of the setup information file.</summary>
        internal nint InfPath { get; set; }

        /// <summary>Gets or sets the attributes of the driver.</summary>
        internal uint PrinterDriverAttributes { get; set; }

        /// <summary>Gets or sets the core drivers the driver depends on.</summary>
        internal nint CoreDriverDependencies { get; set; }

        /// <summary>Gets or sets the date of the oldest inbox driver the driver works with.</summary>
        internal long MinInboxDriverDate { get; set; }

        /// <summary>Gets or sets the version of the oldest inbox driver the driver works with.</summary>
        internal ulong MinInboxDriverVersion { get; set; }
    }
}
