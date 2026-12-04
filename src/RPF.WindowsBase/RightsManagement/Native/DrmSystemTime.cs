// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsStructures.cs.

using System.Runtime.InteropServices;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The Windows <c>SYSTEMTIME</c> structure that the AD RMS client uses for every point in time.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct DrmSystemTime
{
    /// <summary>The size in bytes of the structure.</summary>
    internal const int Size = 16;

    /// <summary>Gets or sets the year.</summary>
    internal ushort Year { get; set; }

    /// <summary>Gets or sets the month, 1 to 12.</summary>
    internal ushort Month { get; set; }

    /// <summary>Gets or sets the day of the week, 0 for Sunday.</summary>
    internal ushort DayOfWeek { get; set; }

    /// <summary>Gets or sets the day of the month.</summary>
    internal ushort Day { get; set; }

    /// <summary>Gets or sets the hour.</summary>
    internal ushort Hour { get; set; }

    /// <summary>Gets or sets the minute.</summary>
    internal ushort Minute { get; set; }

    /// <summary>Gets or sets the second.</summary>
    internal ushort Second { get; set; }

    /// <summary>Gets or sets the milliseconds.</summary>
    internal ushort Milliseconds { get; set; }

    /// <summary>Creates the structure for a point in time.</summary>
    /// <param name="dateTime">The point in time.</param>
    /// <returns>The structure.</returns>
    internal static DrmSystemTime FromDateTime(DateTime dateTime) => new()
    {
        Year = (ushort)dateTime.Year,
        Month = (ushort)dateTime.Month,
        DayOfWeek = (ushort)dateTime.DayOfWeek,
        Day = (ushort)dateTime.Day,
        Hour = (ushort)dateTime.Hour,
        Minute = (ushort)dateTime.Minute,
        Second = (ushort)dateTime.Second,
        Milliseconds = (ushort)dateTime.Millisecond,
    };

    /// <summary>Reads the structure from the bytes that <c>DRMGetUnboundLicenseAttribute</c> returns.</summary>
    /// <param name="buffer">At least <see cref="Size"/> bytes in little-endian order.</param>
    /// <returns>The structure.</returns>
    internal static DrmSystemTime FromBytes(ReadOnlySpan<byte> buffer) => MemoryMarshal.Read<DrmSystemTime>(buffer);

    /// <summary>Converts the structure to a point in time.</summary>
    /// <param name="defaultValue">The value for an all-zero structure, which the service uses for a missing time.</param>
    /// <returns>The point in time, or <paramref name="defaultValue"/>.</returns>
    internal readonly DateTime GetDateTime(DateTime defaultValue) =>
        this == default ? defaultValue : new(Year, Month, Day, Hour, Minute, Second, Milliseconds, DateTimeKind.Unspecified);
}
