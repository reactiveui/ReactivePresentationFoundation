// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies LocalPrintServerIndexedProperty values.</summary>
public enum LocalPrintServerIndexedProperty
{
    /// <summary>Specifies DefaultSpoolDirectory.</summary>
    DefaultSpoolDirectory = 0,

    /// <summary>Specifies PortThreadPriority.</summary>
    PortThreadPriority = 1,

    /// <summary>Specifies DefaultPortThreadPriority.</summary>
    DefaultPortThreadPriority = 2,

    /// <summary>Specifies SchedulerPriority.</summary>
    SchedulerPriority = 3,

    /// <summary>Specifies DefaultSchedulerPriority.</summary>
    DefaultSchedulerPriority = 4,

    /// <summary>Specifies BeepEnabled.</summary>
    BeepEnabled = 5,

    /// <summary>Specifies NetPopup.</summary>
    NetPopup = 6,

    /// <summary>Specifies EventLog.</summary>
    EventLog = 7,

    /// <summary>Specifies MajorVersion.</summary>
    MajorVersion = 8,

    /// <summary>Specifies MinorVersion.</summary>
    MinorVersion = 9,

    /// <summary>Specifies RestartJobOnPoolTimeout.</summary>
    RestartJobOnPoolTimeout = 10,

    /// <summary>Specifies RestartJobOnPoolEnabled.</summary>
    RestartJobOnPoolEnabled = 11,

    /// <summary>Specifies DefaultPrintQueue.</summary>
    DefaultPrintQueue = 12,
}
