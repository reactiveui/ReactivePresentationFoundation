// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintJobStatus values.</summary>
[System.Flags]
public enum PrintJobStatus
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies Paused.</summary>
    Paused = 1,

    /// <summary>Specifies Error.</summary>
    Error = 2,

    /// <summary>Specifies Deleting.</summary>
    Deleting = 4,

    /// <summary>Specifies Spooling.</summary>
    Spooling = 8,

    /// <summary>Specifies Printing.</summary>
    Printing = 16,

    /// <summary>Specifies Offline.</summary>
    Offline = 32,

    /// <summary>Specifies PaperOut.</summary>
    PaperOut = 64,

    /// <summary>Specifies Printed.</summary>
    Printed = 128,

    /// <summary>Specifies Deleted.</summary>
    Deleted = 256,

    /// <summary>Specifies Blocked.</summary>
    Blocked = 512,

    /// <summary>Specifies UserIntervention.</summary>
    UserIntervention = 1_024,

    /// <summary>Specifies Restarted.</summary>
    Restarted = 2_048,

    /// <summary>Specifies Completed.</summary>
    Completed = 4_096,

    /// <summary>Specifies Retained.</summary>
    Retained = 8_192,
}
