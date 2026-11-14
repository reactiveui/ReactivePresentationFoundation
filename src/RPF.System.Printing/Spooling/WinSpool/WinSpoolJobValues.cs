// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.WinSpool;

/// <summary>Reads the values of a print job as the Windows spooler holds them.</summary>
internal static class WinSpoolJobValues
{
    /// <summary>The functions that read the values, by name.</summary>
    private static readonly Dictionary<string, Func<WinJobInfo, object?>> Readers = CreateReaders();

    /// <summary>Reads a value of a print job.</summary>
    /// <param name="job">The values of the job.</param>
    /// <param name="name">The name of the value.</param>
    /// <returns>The value.</returns>
    /// <exception cref="Win32Exception">The name is no value of a print job.</exception>
    internal static object? Read(WinJobInfo job, string name) =>
        Readers.TryGetValue(name, out var reader) ? reader(job) : throw new Win32Exception(PrintSpoolerError.InvalidParameter);

    /// <summary>Creates the functions that read the values.</summary>
    /// <returns>The functions, by name.</returns>
    private static Dictionary<string, Func<WinJobInfo, object?>> CreateReaders()
    {
        Dictionary<string, Func<WinJobInfo, object?>> readers = [with(StringComparer.Ordinal)];
        readers[PrintJobValueNames.Name] = static job => job.Document;
        readers[PrintJobValueNames.JobIdentifier] = static job => job.JobIdentifier;
        readers[PrintJobValueNames.Submitter] = static job => job.UserName;
        readers[PrintJobValueNames.Priority] = static job =>
            (PrintJobPriority)Math.Clamp(job.Priority, (int)PrintJobPriority.Minimum, (int)PrintJobPriority.Maximum);
        readers[PrintJobValueNames.PositionInQueue] = static job => job.Position;
        readers[PrintJobValueNames.StartTimeOfDay] = static job => job.StartTime;
        readers[PrintJobValueNames.UntilTimeOfDay] = static job => job.UntilTime;
        readers[PrintJobValueNames.NumberOfPages] = static job => job.TotalPages;
        readers[PrintJobValueNames.NumberOfPagesPrinted] = static job => job.PagesPrinted;
        readers[PrintJobValueNames.JobSize] = static job => job.Size;
        readers[PrintJobValueNames.TimeJobSubmitted] = static job => job.Submitted;
        readers[PrintJobValueNames.TimeSinceStartedPrinting] = static job => job.Time;
        readers[PrintJobValueNames.JobStatus] = static job => (PrintJobStatus)job.Status;
        return readers;
    }
}
