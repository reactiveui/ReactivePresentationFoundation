// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.WinSpool;

/// <summary>The values the Windows spooler keeps for a print job, as its JOB_INFO_2 structure holds them.</summary>
/// <param name="JobIdentifier">The identifier of the job.</param>
/// <param name="Document">The name of the document.</param>
/// <param name="UserName">The name of the user who owns the job.</param>
/// <param name="Status">The JOB_STATUS flags.</param>
/// <param name="Priority">The priority, from 1 to 99.</param>
/// <param name="Position">The position of the job in the queue, from 1.</param>
/// <param name="StartTime">The first minute of the day the job may print at, in minutes after midnight in universal time.</param>
/// <param name="UntilTime">The last minute of the day the job may print at.</param>
/// <param name="TotalPages">The number of pages of the job.</param>
/// <param name="PagesPrinted">The number of pages printed so far.</param>
/// <param name="Size">The size of the job in bytes.</param>
/// <param name="Submitted">The time the job was submitted, in universal time.</param>
/// <param name="Time">The time the job has been printing for, in milliseconds.</param>
internal sealed record WinJobInfo(
    int JobIdentifier,
    string? Document,
    string? UserName,
    uint Status,
    int Priority,
    int Position,
    int StartTime,
    int UntilTime,
    int TotalPages,
    int PagesPrinted,
    int Size,
    DateTime Submitted,
    int Time);
