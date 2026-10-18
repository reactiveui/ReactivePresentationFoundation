// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintQueueAttributes values.</summary>
[System.Flags]
public enum PrintQueueAttributes
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies Queued.</summary>
    Queued = 1,

    /// <summary>Specifies Direct.</summary>
    Direct = 2,

    /// <summary>Specifies Shared.</summary>
    Shared = 8,

    /// <summary>Specifies Hidden.</summary>
    Hidden = 32,

    /// <summary>Specifies EnableDevQuery.</summary>
    EnableDevQuery = 128,

    /// <summary>Specifies KeepPrintedJobs.</summary>
    KeepPrintedJobs = 256,

    /// <summary>Specifies ScheduleCompletedJobsFirst.</summary>
    ScheduleCompletedJobsFirst = 512,

    /// <summary>Specifies EnableBidi.</summary>
    EnableBidi = 2_048,

    /// <summary>Specifies RawOnly.</summary>
    RawOnly = 4_096,

    /// <summary>Specifies Published.</summary>
    Published = 8_192,
}
