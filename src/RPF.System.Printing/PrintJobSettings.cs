// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print job settings.</summary>
public class PrintJobSettings
{
    /// <summary>Initializes a new instance of the <see cref="PrintJobSettings"/> class.</summary>
    internal PrintJobSettings()
    {
    }

    /// <summary>Gets or sets the current print ticket.</summary>
    public PrintTicket CurrentPrintTicket { get; set; }

    /// <summary>Gets or sets the description.</summary>
    public string Description { get; set; }
}
