// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted for Reactive Presentation Foundation. See DOTNET-WPF-LICENSE.txt.

namespace System.Printing;

/// <summary>Specifies PrintServerEventLoggingTypes values.</summary>
[System.Flags]
public enum PrintServerEventLoggingTypes
{
    /// <summary>Specifies None.</summary>
    None = 0,

    /// <summary>Specifies LogPrintingSuccessEvents.</summary>
    LogPrintingSuccessEvents = 1,

    /// <summary>Specifies LogPrintingErrorEvents.</summary>
    LogPrintingErrorEvents = 2,

    /// <summary>Specifies LogPrintingWarningEvents.</summary>
    LogPrintingWarningEvents = LogPrintingSuccessEvents | LogPrintingErrorEvents,

    /// <summary>Specifies LogPrintingInformationEvents.</summary>
    LogPrintingInformationEvents = 4,

    /// <summary>Specifies LogAllPrintingEvents.</summary>
    LogAllPrintingEvents = LogPrintingSuccessEvents | LogPrintingInformationEvents,
}
