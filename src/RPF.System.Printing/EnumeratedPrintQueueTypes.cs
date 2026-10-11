// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies EnumeratedPrintQueueTypes values.</summary>
[System.Flags]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1008", Justification = "The genuine WPF enum has no zero-valued member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1135", Justification = "The genuine WPF flags enum has no zero-valued member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2329", Justification = "The genuine WPF flags enum has no zero-valued member.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1154", Justification = "Preserves the pinned WPF runtime enum field declaration order.")]
public enum EnumeratedPrintQueueTypes
{
    /// <summary>Specifies Local.</summary>
    Local = 64,

    /// <summary>Specifies Shared.</summary>
    Shared = 8,

    /// <summary>Specifies Connections.</summary>
    Connections = 16,

    /// <summary>Specifies TerminalServer.</summary>
    TerminalServer = 32_768,

    /// <summary>Specifies Fax.</summary>
    Fax = 16_384,

    /// <summary>Specifies KeepPrintedJobs.</summary>
    KeepPrintedJobs = 256,

    /// <summary>Specifies EnableBidi.</summary>
    EnableBidi = 2_048,

    /// <summary>Specifies RawOnly.</summary>
    RawOnly = 4_096,

    /// <summary>Specifies WorkOffline.</summary>
    WorkOffline = 1_024,

    /// <summary>Specifies PublishedInDirectoryServices.</summary>
    PublishedInDirectoryServices = 8_192,

    /// <summary>Specifies DirectPrinting.</summary>
    DirectPrinting = 2,

    /// <summary>Specifies Queued.</summary>
    Queued = 1,

    /// <summary>Specifies PushedUserConnection.</summary>
    PushedUserConnection = 131_072,

    /// <summary>Specifies PushedMachineConnection.</summary>
    PushedMachineConnection = 262_144,

    /// <summary>Specifies EnableDevQuery.</summary>
    EnableDevQuery = 128,
}
