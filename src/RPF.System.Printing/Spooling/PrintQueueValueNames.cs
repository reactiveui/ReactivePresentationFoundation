// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling;

/// <summary>The names of the settings a spooler keeps for a print queue. They match the names of the print queue properties.</summary>
internal static class PrintQueueValueNames
{
    /// <summary>The name of the queue; a string.</summary>
    internal const string Name = nameof(PrintQueue.Name);

    /// <summary>The name the queue is shared under; a string.</summary>
    internal const string ShareName = nameof(PrintQueue.ShareName);

    /// <summary>The comment; a string.</summary>
    internal const string Comment = nameof(PrintQueue.Comment);

    /// <summary>The location; a string.</summary>
    internal const string Location = nameof(PrintQueue.Location);

    /// <summary>The description; a string.</summary>
    internal const string Description = nameof(PrintQueue.Description);

    /// <summary>The priority of the queue; an integer.</summary>
    internal const string Priority = nameof(PrintQueue.Priority);

    /// <summary>The priority of new jobs; an integer.</summary>
    internal const string DefaultPriority = nameof(PrintQueue.DefaultPriority);

    /// <summary>The first minute of the day the queue prints; an integer.</summary>
    internal const string StartTimeOfDay = nameof(PrintQueue.StartTimeOfDay);

    /// <summary>The last minute of the day the queue prints; an integer.</summary>
    internal const string UntilTimeOfDay = nameof(PrintQueue.UntilTimeOfDay);

    /// <summary>The speed of the printer; an integer.</summary>
    internal const string AveragePagesPerMinute = nameof(PrintQueue.AveragePagesPerMinute);

    /// <summary>The number of jobs in the queue; an integer.</summary>
    internal const string NumberOfJobs = nameof(PrintQueue.NumberOfJobs);

    /// <summary>The attributes; a <see cref="PrintQueueAttributes"/> value.</summary>
    internal const string QueueAttributes = nameof(PrintQueue.QueueAttributes);

    /// <summary>The name of the driver; a string.</summary>
    internal const string QueueDriver = nameof(PrintQueue.QueueDriver);

    /// <summary>The names of the ports, separated by commas; a string.</summary>
    internal const string QueuePort = nameof(PrintQueue.QueuePort);

    /// <summary>The name of the print processor; a string.</summary>
    internal const string QueuePrintProcessor = nameof(PrintQueue.QueuePrintProcessor);

    /// <summary>The name of the server the queue is on; a string.</summary>
    internal const string HostingPrintServer = nameof(PrintQueue.HostingPrintServer);

    /// <summary>The status; a <see cref="PrintQueueStatus"/> value.</summary>
    internal const string QueueStatus = nameof(PrintQueue.QueueStatus);

    /// <summary>The path of the separator page file; a string.</summary>
    internal const string SeparatorFile = nameof(PrintQueue.SeparatorFile);

    /// <summary>The print ticket with the defaults of the queue; a <see cref="PrintTicket"/> or null.</summary>
    internal const string DefaultPrintTicket = nameof(PrintQueue.DefaultPrintTicket);

    /// <summary>The print ticket with the defaults of the current user; a <see cref="PrintTicket"/> or null.</summary>
    internal const string UserPrintTicket = nameof(PrintQueue.UserPrintTicket);
}
