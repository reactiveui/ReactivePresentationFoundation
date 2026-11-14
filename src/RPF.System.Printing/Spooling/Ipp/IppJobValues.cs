// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Printing.Spooling.Ipp;

/// <summary>Translates the attributes of an IPP job to the values of a print job.</summary>
internal static class IppJobValues
{
    /// <summary>The number of bytes of the unit IPP reports job sizes in.</summary>
    private const int BytesPerKilobyte = 1024;

    /// <summary>The value of the job state "held".</summary>
    private const int Held = 4;

    /// <summary>The value of the job state "processing".</summary>
    private const int Processing = 5;

    /// <summary>The value of the job state "stopped".</summary>
    private const int Stopped = 6;

    /// <summary>The value of the job state "canceled".</summary>
    private const int Canceled = 7;

    /// <summary>The value of the job state "aborted".</summary>
    private const int Aborted = 8;

    /// <summary>The value of the job state "completed".</summary>
    private const int Completed = 9;

    /// <summary>The readers of the print job values, by the name of the value.</summary>
    private static readonly Dictionary<string, Func<IppGroup, DateTimeOffset, object?>> Readers = CreateReaders();

    /// <summary>Reads a value of a print job from the attributes of its IPP job.</summary>
    /// <param name="job">The attributes of the job.</param>
    /// <param name="name">The name of the value, one of <see cref="PrintJobValueNames"/>.</param>
    /// <param name="now">The current time, for the time a job has been printing.</param>
    /// <returns>The value.</returns>
    /// <exception cref="Win32Exception">The name is no print job value.</exception>
    internal static object? Read(IppGroup job, string name, DateTimeOffset now) =>
        Readers.TryGetValue(name, out var reader) ? reader(job, now) : throw new Win32Exception(PrintSpoolerError.InvalidParameter);

    /// <summary>Creates the readers of the print job values.</summary>
    /// <returns>The readers, by the name of the value.</returns>
    private static Dictionary<string, Func<IppGroup, DateTimeOffset, object?>> CreateReaders()
    {
        Dictionary<string, Func<IppGroup, DateTimeOffset, object?>> readers = [with(StringComparer.Ordinal)];
        readers[PrintJobValueNames.Name] = static (job, _) => job.Find("job-name")?.Text;
        readers[PrintJobValueNames.JobIdentifier] = static (job, _) => job.Find("job-id")?.Number ?? 0;
        readers[PrintJobValueNames.Submitter] = static (job, _) => job.Find("job-originating-user-name")?.Text;
        readers[PrintJobValueNames.Priority] = static (job, _) => ReadPriority(job);
        readers[PrintJobValueNames.PositionInQueue] = static (job, _) => (job.Find("number-of-intervening-jobs")?.Number ?? 0) + 1;
        readers[PrintJobValueNames.StartTimeOfDay] = static (_, _) => 0;
        readers[PrintJobValueNames.UntilTimeOfDay] = static (_, _) => 0;
        readers[PrintJobValueNames.NumberOfPages] = static (job, _) => job.Find("job-impressions")?.Number ?? job.Find("job-media-sheets")?.Number ?? 0;
        readers[PrintJobValueNames.NumberOfPagesPrinted] = static (job, _) => job.Find("job-impressions-completed")?.Number ?? job.Find("job-media-sheets-completed")?.Number ?? 0;
        readers[PrintJobValueNames.JobSize] = static (job, _) => (job.Find("job-k-octets")?.Number ?? 0) * BytesPerKilobyte;
        readers[PrintJobValueNames.TimeJobSubmitted] = static (job, _) => DateTimeOffset.FromUnixTimeSeconds(job.Find("time-at-creation")?.Number ?? 0).UtcDateTime;
        readers[PrintJobValueNames.TimeSinceStartedPrinting] = static (job, now) => ReadPrintingTime(job, now);
        readers[PrintJobValueNames.JobStatus] = static (job, _) => ReadStatus(job);
        return readers;
    }

    /// <summary>Reads the priority of a job, which IPP counts from one to a hundred.</summary>
    /// <param name="job">The attributes of the job.</param>
    /// <returns>The priority, within the range of print job priorities.</returns>
    private static PrintJobPriority ReadPriority(IppGroup job) =>
        (PrintJobPriority)Math.Clamp(job.Find("job-priority")?.Number ?? (int)PrintJobPriority.Default, (int)PrintJobPriority.Minimum, (int)PrintJobPriority.Maximum);

    /// <summary>Reads how long a job has been printing.</summary>
    /// <param name="job">The attributes of the job.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The milliseconds since the job started to print; zero for a job that has not started.</returns>
    private static int ReadPrintingTime(IppGroup job, DateTimeOffset now)
    {
        if (job.Find("time-at-processing")?.Number is not { } started || started <= 0)
        {
            return 0;
        }

        var elapsed = now - DateTimeOffset.FromUnixTimeSeconds(started);
        return (int)Math.Clamp(elapsed.TotalMilliseconds, 0, int.MaxValue);
    }

    /// <summary>Reads the status of a print job from the state of its IPP job and the reasons for it.</summary>
    /// <param name="job">The attributes of the job.</param>
    /// <returns>The status.</returns>
    private static PrintJobStatus ReadStatus(IppGroup job)
    {
        var status = job.Find("job-state")?.Number switch
        {
            Held => PrintJobStatus.Paused,
            Processing => PrintJobStatus.Printing,
            Stopped => PrintJobStatus.Blocked,
            Canceled => PrintJobStatus.Deleted,
            Aborted => PrintJobStatus.Error,
            Completed => PrintJobStatus.Completed | PrintJobStatus.Printed,
            _ => PrintJobStatus.None,
        };
        foreach (var reason in job.Find("job-state-reasons")?.Values ?? [])
        {
            // A job whose document has not arrived yet is still being spooled; CUPS holds it until then.
            status = reason is "job-incoming" ? (status & ~PrintJobStatus.Paused) | PrintJobStatus.Spooling : status;
        }

        return status;
    }
}
