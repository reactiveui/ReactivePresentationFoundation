// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Printing;

/// <summary>PrintTicket keyword scoping prefix.</summary>
[System.Runtime.InteropServices.ComVisible(false)]
public enum PrintTicketScope
{
    /// <summary>Scope for keywords with "Page" prefix.</summary>
    PageScope = 0,

    /// <summary>Scope for keywords with "Document" prefix.</summary>
    DocumentScope = 1,

    /// <summary>Scope for keywords with "Job" prefix.</summary>
    JobScope = 2,
}
