// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintJobSettings.cpp.
namespace System.Printing;

#nullable disable annotations

/// <summary>Holds the print ticket and the description of the next print job of a queue.</summary>
public class PrintJobSettings
{
    /// <summary>Ties the settings to the thread that created them.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>Stores the print ticket of the job.</summary>
    private PrintTicket _printTicket;

    /// <summary>Stores the description of the job.</summary>
    private string _description;

    /// <summary>Initializes a new instance of the <see cref="PrintJobSettings"/> class.</summary>
    /// <param name="userPrintTicket">The print ticket of the job.</param>
    internal PrintJobSettings(PrintTicket userPrintTicket) => _printTicket = userPrintTicket;

    /// <summary>Gets or sets the print ticket of the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the settings.</exception>
    public PrintTicket CurrentPrintTicket
    {
        get
        {
            _access.VerifyAccess();
            return _printTicket;
        }

        set
        {
            _access.VerifyAccess();
            _printTicket = value;
        }
    }

    /// <summary>Gets or sets the description of the job.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the settings.</exception>
    public string Description
    {
        get
        {
            _access.VerifyAccess();
            return _description;
        }

        set
        {
            _access.VerifyAccess();
            _description = value;
        }
    }
}
