// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Xps.Serialization;

/// <summary>Specifies the PrintTicketLevel enumeration contract.</summary>
public enum PrintTicketLevel
{
    /// <summary>The None value.</summary>
    None = 0,

    /// <summary>The FixedDocumentSequencePrintTicket value.</summary>
    FixedDocumentSequencePrintTicket = 1,

    /// <summary>The FixedDocumentPrintTicket value.</summary>
    FixedDocumentPrintTicket = 2,

    /// <summary>The FixedPagePrintTicket value.</summary>
    FixedPagePrintTicket = 3,
}
