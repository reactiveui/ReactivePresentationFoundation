// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>The names of the values a spooler keeps for a print job. They match the names of the print job properties.</summary>
internal static class PrintJobValueNames
{
    /// <summary>The name of the job; a string.</summary>
    internal const string Name = nameof(PrintSystemObject.Name);

    /// <summary>The identifier of the job in its queue; an integer.</summary>
    internal const string JobIdentifier = nameof(PrintSystemJobInfo.JobIdentifier);

    /// <summary>The user who submitted the job; a string.</summary>
    internal const string Submitter = nameof(PrintSystemJobInfo.Submitter);

    /// <summary>The priority of the job; a <see cref="PrintJobPriority"/> value.</summary>
    internal const string Priority = nameof(PrintSystemJobInfo.Priority);

    /// <summary>The position of the job in its queue, starting at one; an integer.</summary>
    internal const string PositionInQueue = nameof(PositionInQueue);

    /// <summary>The first minute of the day the job may print; an integer.</summary>
    internal const string StartTimeOfDay = nameof(PrintSystemJobInfo.StartTimeOfDay);

    /// <summary>The last minute of the day the job may print; an integer.</summary>
    internal const string UntilTimeOfDay = nameof(PrintSystemJobInfo.UntilTimeOfDay);

    /// <summary>The number of pages of the job; an integer.</summary>
    internal const string NumberOfPages = nameof(PrintSystemJobInfo.NumberOfPages);

    /// <summary>The number of pages already printed; an integer.</summary>
    internal const string NumberOfPagesPrinted = nameof(PrintSystemJobInfo.NumberOfPagesPrinted);

    /// <summary>The size of the job in bytes; an integer.</summary>
    internal const string JobSize = nameof(PrintSystemJobInfo.JobSize);

    /// <summary>The time the job was submitted, in coordinated universal time; a <see cref="DateTime"/>.</summary>
    internal const string TimeJobSubmitted = nameof(PrintSystemJobInfo.TimeJobSubmitted);

    /// <summary>The milliseconds since the job started to print; an integer.</summary>
    internal const string TimeSinceStartedPrinting = nameof(PrintSystemJobInfo.TimeSinceStartedPrinting);

    /// <summary>The status of the job; a <see cref="PrintJobStatus"/> value.</summary>
    internal const string JobStatus = nameof(PrintSystemJobInfo.JobStatus);
}
