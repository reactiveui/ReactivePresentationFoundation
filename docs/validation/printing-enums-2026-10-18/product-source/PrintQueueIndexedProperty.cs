// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintQueueIndexedProperty values.</summary>
public enum PrintQueueIndexedProperty
{
    /// <summary>Specifies Name.</summary>
    Name = 0,

    /// <summary>Specifies ShareName.</summary>
    ShareName = 1,

    /// <summary>Specifies Comment.</summary>
    Comment = 2,

    /// <summary>Specifies Location.</summary>
    Location = 3,

    /// <summary>Specifies Description.</summary>
    Description = 4,

    /// <summary>Specifies Priority.</summary>
    Priority = 5,

    /// <summary>Specifies DefaultPriority.</summary>
    DefaultPriority = 6,

    /// <summary>Specifies StartTimeOfDay.</summary>
    StartTimeOfDay = 7,

    /// <summary>Specifies UntilTimeOfDay.</summary>
    UntilTimeOfDay = 8,

    /// <summary>Specifies AveragePagesPerMinute.</summary>
    AveragePagesPerMinute = 9,

    /// <summary>Specifies NumberOfJobs.</summary>
    NumberOfJobs = 10,

    /// <summary>Specifies QueueAttributes.</summary>
    QueueAttributes = 11,

    /// <summary>Specifies QueueDriver.</summary>
    QueueDriver = 12,

    /// <summary>Specifies QueuePort.</summary>
    QueuePort = 13,

    /// <summary>Specifies QueuePrintProcessor.</summary>
    QueuePrintProcessor = 14,

    /// <summary>Specifies HostingPrintServer.</summary>
    HostingPrintServer = 15,

    /// <summary>Specifies QueueStatus.</summary>
    QueueStatus = 16,

    /// <summary>Specifies SeparatorFile.</summary>
    SeparatorFile = 17,

    /// <summary>Specifies UserPrintTicket.</summary>
    UserPrintTicket = 18,

    /// <summary>Specifies DefaultPrintTicket.</summary>
    DefaultPrintTicket = 19,
}
