// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintQueueStatus values.</summary>
[System.Flags]
public enum PrintQueueStatus
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies Paused.</summary>
    Paused = 1,

    /// <summary>Specifies Error.</summary>
    Error = 2,

    /// <summary>Specifies PendingDeletion.</summary>
    PendingDeletion = 4,

    /// <summary>Specifies PaperJam.</summary>
    PaperJam = 8,

    /// <summary>Specifies PaperOut.</summary>
    PaperOut = 16,

    /// <summary>Specifies ManualFeed.</summary>
    ManualFeed = 32,

    /// <summary>Specifies PaperProblem.</summary>
    PaperProblem = 64,

    /// <summary>Specifies Offline.</summary>
    Offline = 128,

    /// <summary>Specifies IOActive.</summary>
    IOActive = 256,

    /// <summary>Specifies Busy.</summary>
    Busy = 512,

    /// <summary>Specifies Printing.</summary>
    Printing = 1_024,

    /// <summary>Specifies OutputBinFull.</summary>
    OutputBinFull = 2_048,

    /// <summary>Specifies NotAvailable.</summary>
    NotAvailable = 4_096,

    /// <summary>Specifies Waiting.</summary>
    Waiting = 8_192,

    /// <summary>Specifies Processing.</summary>
    Processing = 16_384,

    /// <summary>Specifies Initializing.</summary>
    Initializing = 32_768,

    /// <summary>Specifies WarmingUp.</summary>
    WarmingUp = 65_536,

    /// <summary>Specifies TonerLow.</summary>
    TonerLow = 131_072,

    /// <summary>Specifies NoToner.</summary>
    NoToner = 262_144,

    /// <summary>Specifies PagePunt.</summary>
    PagePunt = 524_288,

    /// <summary>Specifies UserIntervention.</summary>
    UserIntervention = 1_048_576,

    /// <summary>Specifies OutOfMemory.</summary>
    OutOfMemory = 2_097_152,

    /// <summary>Specifies DoorOpen.</summary>
    DoorOpen = 4_194_304,

    /// <summary>Specifies ServerUnknown.</summary>
    ServerUnknown = 8_388_608,

    /// <summary>Specifies PowerSave.</summary>
    PowerSave = 16_777_216,
}
