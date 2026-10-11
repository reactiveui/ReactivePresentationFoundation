// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/PrintSystemExceptions/PrintSystemException.cs.
using System.Collections.Frozen;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace System.Printing;

/// <summary>Resolves the messages of the print system exceptions from their resource keys.</summary>
internal static class PrintSystemMessages
{
    /// <summary>The resource key of the generic print system message.</summary>
    internal const string Generic = "PrintSystemException.Generic";

    /// <summary>The resource key of the generic print queue message.</summary>
    internal const string PrintQueueGeneric = "PrintSystemException.PrintQueue.Generic";

    /// <summary>The resource key of the generic print server message.</summary>
    internal const string PrintServerGeneric = "PrintSystemException.PrintServer.Generic";

    /// <summary>The resource key of the commit failure message.</summary>
    internal const string CommitAttributes = "PrintSystemException.CommitPrintSystemAttributesException";

    /// <summary>The resource key of the canceled printing message.</summary>
    internal const string PrintingCancelled = "PrintSystemException.PrintingCancelled.Generic";

    /// <summary>The resource key of the text used when a Win32 code has no known description.</summary>
    internal const string UnknownWin32Error = "PrintSystemException.UnknownWin32Error";

    /// <summary>The resource key of the failure to bind the print ticket provider to a printer.</summary>
    internal const string ProviderBindFail = "PrintConfig.Provider.BindFail";

    /// <summary>The resource key of the failure to convert a DEVMODE to a print ticket.</summary>
    internal const string ProviderDevMode2PrintTicketFail = "PrintConfig.Provider.DevMode2PTFail";

    /// <summary>The resource key of the failure to convert a print ticket to a DEVMODE.</summary>
    internal const string ProviderPrintTicket2DevModeFail = "PrintConfig.Provider.PT2DevModeFail";

    /// <summary>The English resource table of the System.Printing exception strings.</summary>
    private static readonly FrozenDictionary<string, string> Resources = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [Generic] = "Print System exception.",
        [PrintingCancelled] = "Printing was canceled. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.Populate"] = "An exception occurred while populating the properties for the PrintQueue object. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.Refresh"] = "An exception occurred while refreshing the properties for the PrintQueue object. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.GetUninitializedProperty"] = "An exception occurred while initializing an attribute of the PrintQueue object. Win32 error: {0}",
        ["PrintSystemException.PrintQueues.Enumerate"] = "An exception occurred while enumerating PrintQueue objects. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.Commit"] = "An exception occurred while committing the properties for the PrintQueue object. Win32 error: {0}",
        [CommitAttributes] = "An exception occurred while committing the properties.",
        [PrintQueueGeneric] = "An exception occurred while creating the PrintQueue object. Win32 error: {0}",
        ["PrintSystemException.PrintServer.Refresh"] = "An exception occurred while refreshing the properties for the PrintServer object. Win32 error: {0}",
        ["PrintSystemException.PrintServer.Commit"] = "An exception occurred while committing the properties for the PrintServer object. Win32 error: {0}",
        ["PrintSystemException.PrintServer.GetUninitializedProperty"] = "An exception occurred while initializing an attribute of the PrintQueue object. Win32 error: {0}",
        ["PrintSystemException.PropertyIsReadOnly"] = "Property is read-only.",
        [PrintServerGeneric] = "An exception occurred while creating the PrintServer object. Win32 error: {0}",
        ["PrintSystemException.PrintServer.NameCannotChange"] = "The name of a PrintServer object cannot be changed. ",
        ["PrintSystemException.PrintServer.InstallPrintQueue"] = "An exception occurred while installing a print queue. Win32 error: {0}",
        ["PrintSystemException.PrintServer.MajorVersionCannotChange"] = "The major version of a PrintServer object cannot be changed. ",
        ["PrintSystemException.PrintServer.MinorVersionCannotChange"] = "The minor version of a PrintServer object cannot be changed.",
        ["PrintSystemException.PrintServer.SubSystemVersionCannotChange"] = "The OS version of a PrintServer object cannot be changed.",
        ["PrintSystemException.PrintServer.AddConnection"] = "An exception occurred while creating the printer connection. Win32 error: {0}",
        ["PrintSystemException.PrintServer.SetDefaultPrinter"] = "An exception occurred while setting the default printer. Win32 error: {0}",
        ["PrintSystemException.PrintServer.AddPrinter"] = "An exception occurred while installing the print queue. Win32 error: {0}",
        ["PrintSystemException.PrintServer.DeletePrintQueue"] = "An exception occurred while deleting a print queue. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.AddPrinter"] = "An exception occurred while installing a print queue. Win32 error: {0}",
        ["PrintSystemException.PrintServer.GetDefaultPrinter"] = "An exception occurred while getting the default printer. Win32 error: {0}",
        [UnknownWin32Error] = "Unknown Win32 error",
        ["PrintSystemException.PrintQueue.Purge"] = "An exception occurred while the queue was purged. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.Pause"] = "An exception occurred while the queue was paused. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.Resume"] = "An exception occurred while the queue was resumed. Win32 error: {0}",
        ["PrintSystemException.PrintQueue.XpsDeviceQuery"] = "An exception occurred while querying the identity of the device.",
        ["PrintSystemException.PrintJob.PopulateJobProperties"] = "An exception occurred while populating the object. Win32 error: {0}",
        ["PrintSystemException.PrintQueueStream.Flush"] = "An exception occurred while trying to flush the print queue stream. Win32 error: {0}",
        ["PrintSystemException.PrintQueueStream.Write"] = "An exception occurred while trying to write to the print queue stream. Win32 error: {0}",
        ["PrintSystemException.PrintSystemAttributeValueDictionary.IsReadOnly"] = "The collection is read-only.",
        ["PrintSystemException.PrintSystemJobInfo.AddJob"] = "An exception occurred while adding a job. Win32 error: {0}",
        ["PrintSystemException.PrintSystemJobInfo.Create"] = "An exception occurred while creating print job information. Check inner exception for details.",
        ["PrintSystemException.PrintSystemJobInfo.Deleted"] = "The print job was deleted.",
        ["PrintSystemException.PrintSystemJobInfo.Generic"] = "An exception occurred while setting the print job. Win32 error: {0}",
        ["PrintSystemException.PrintSystemJobInfo.Refresh"] = "An exception occurred while refreshing print job information. Win32 error: {0}",
        ["PrintSystemException.PrintSystemJobInfo.XpsDocumentEvent"] = "An exception occurred while calling XpsDocumentEvent.",
        [ProviderBindFail] = "PrintTicket provider failed to bind to printer. Win32 error: {0}",
        [ProviderDevMode2PrintTicketFail] = "PrintTicket provider failed to convert DEVMODE to PrintTicket. Win32 error: {0}",
        [ProviderPrintTicket2DevModeFail] = "PrintTicket provider failed to convert PrintTicket to DEVMODE. Win32 error: {0}",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The descriptions of the Win32 codes the print system reports most often, used where the OS cannot format them.</summary>
    private static readonly FrozenDictionary<int, string> Win32Descriptions = new Dictionary<int, string>
    {
        [0] = "The operation completed successfully.",
        [2] = "The system cannot find the file specified.",
        [5] = "Access is denied.",
        [6] = "The handle is invalid.",
        [8] = "Not enough memory resources are available to process this command.",
        [50] = "The request is not supported.",
        [87] = "The parameter is incorrect.",
        [122] = "The data area passed to a system call is too small.",
        [1223] = "The operation was canceled by the user.",
        [1722] = "The RPC server is unavailable.",
        [1795] = "The specified printer driver is already installed.",
        [1796] = "The specified port is unknown.",
        [1797] = "The printer driver is unknown.",
        [1798] = "The print processor is unknown.",
        [1801] = "The printer name is invalid.",
        [1802] = "The printer already exists.",
        [1803] = "The printer command is invalid.",
        [1804] = "The specified datatype is invalid.",
        [1905] = "The specified printer has been deleted.",
        [1906] = "The state of the printer is invalid.",
        [2114] = "The Server service is not started.",
        [3012] = "No printers were found.",
        [3015] = "The specified printer or disk device has been paused.",
        [3019] = "The specified printer handle is already being waited on.",
    }.ToFrozenDictionary();

    /// <summary>Gets the message stored under a resource key.</summary>
    /// <param name="resourceKey">The resource key, or literal text.</param>
    /// <returns>The resource text; the argument itself when it is not a known key, so callers may pass plain messages.</returns>
    internal static string? Get(string? resourceKey)
    {
        if (resourceKey is null)
        {
            return null;
        }

        return Resources.TryGetValue(resourceKey, out var text) ? text : resourceKey;
    }

    /// <summary>Gets the message stored under a resource key, completed with the description of an error code.</summary>
    /// <param name="errorCode">The HRESULT of the failure.</param>
    /// <param name="resourceKey">The resource key, or literal text.</param>
    /// <returns>The formatted message.</returns>
    internal static string? Get(int errorCode, string? resourceKey)
    {
        if (resourceKey is null || !Resources.TryGetValue(resourceKey, out var format))
        {
            // WPF fails with an ArgumentNullException for text that is not a resource key. RPF keeps the text instead.
            return resourceKey;
        }

        return PrinterHResult.HResultFacility(errorCode) == PrinterHResult.Win32Facility
            ? string.Format(CultureInfo.CurrentCulture, format, DescribeWin32Error(PrinterHResult.HResultCode(errorCode)))
            : string.Format(CultureInfo.CurrentCulture, format, errorCode);
    }

    /// <summary>Describes a Win32 error code.</summary>
    /// <param name="win32Error">The Win32 error code.</param>
    /// <returns>The description of the code.</returns>
    internal static string DescribeWin32Error(int win32Error)
    {
        if (OperatingSystem.IsWindows())
        {
            return new Win32Exception(win32Error).Message;
        }

        return Win32Descriptions.TryGetValue(win32Error, out var description) ? description : Resources[UnknownWin32Error];
    }
}
