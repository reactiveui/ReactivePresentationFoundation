// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>The operation codes of the IPP requests the print system sends, including the CUPS extensions.</summary>
internal static class IppOperation
{
    /// <summary>Prints a document as a new job.</summary>
    internal const int PrintJob = 0x0002;

    /// <summary>Creates a job without a document.</summary>
    internal const int CreateJob = 0x0005;

    /// <summary>Sends a document of a job.</summary>
    internal const int SendDocument = 0x0006;

    /// <summary>Cancels a job.</summary>
    internal const int CancelJob = 0x0008;

    /// <summary>Reads the attributes of a job.</summary>
    internal const int GetJobAttributes = 0x0009;

    /// <summary>Lists the jobs of a printer.</summary>
    internal const int GetJobs = 0x000A;

    /// <summary>Reads the attributes of a printer.</summary>
    internal const int GetPrinterAttributes = 0x000B;

    /// <summary>Holds a job back.</summary>
    internal const int HoldJob = 0x000C;

    /// <summary>Releases a held job.</summary>
    internal const int ReleaseJob = 0x000D;

    /// <summary>Prints a job again.</summary>
    internal const int RestartJob = 0x000E;

    /// <summary>Stops a printer.</summary>
    internal const int PausePrinter = 0x0010;

    /// <summary>Starts a stopped printer.</summary>
    internal const int ResumePrinter = 0x0011;

    /// <summary>Removes all jobs of a printer.</summary>
    internal const int PurgeJobs = 0x0012;

    /// <summary>Reads the default printer of a CUPS server.</summary>
    internal const int CupsGetDefault = 0x4001;

    /// <summary>Lists the printers of a CUPS server.</summary>
    internal const int CupsGetPrinters = 0x4002;

    /// <summary>Adds or changes a printer of a CUPS server.</summary>
    internal const int CupsAddModifyPrinter = 0x4003;

    /// <summary>Removes a printer of a CUPS server.</summary>
    internal const int CupsDeletePrinter = 0x4004;

    /// <summary>Sets the default printer of a CUPS server.</summary>
    internal const int CupsSetDefault = 0x400A;
}
