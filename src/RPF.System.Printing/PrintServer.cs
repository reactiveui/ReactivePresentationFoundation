// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Printing.IndexedProperties;
using System.Threading;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print server.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Design", "SST1472", Justification = "WPF declares these parameter lists.")]
public class PrintServer : PrintSystemObject
{
    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    public PrintServer()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintServer(PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The path.</param>
    public PrintServer(string path)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="propertiesFilter">The properties filter.</param>
    public PrintServer(string path, PrintServerIndexedProperty[] propertiesFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintServer(string path, PrintServerIndexedProperty[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintServer(string path, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="propertiesFilter">The properties filter.</param>
    public PrintServer(string path, string[] propertiesFilter)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The path.</param>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <param name="desiredAccess">The desired access.</param>
    public PrintServer(string path, string[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
    {
    }

    /// <summary>Gets or sets a value indicating whether beep enabled applies.</summary>
    public bool BeepEnabled { get; set; }

    /// <summary>Gets the default port thread priority.</summary>
    public ThreadPriority DefaultPortThreadPriority { get; }

    /// <summary>Gets the default scheduler priority.</summary>
    public ThreadPriority DefaultSchedulerPriority { get; }

    /// <summary>Gets or sets the default spool directory.</summary>
    public string DefaultSpoolDirectory { get; set; }

    /// <summary>Gets or sets the event log.</summary>
    public PrintServerEventLoggingTypes EventLog { get; set; }

    /// <summary>Gets the major version.</summary>
    public int MajorVersion { get; }

    /// <summary>Gets the minor version.</summary>
    public int MinorVersion { get; }

    /// <summary>Gets or sets a value indicating whether net popup applies.</summary>
    public bool NetPopup { get; set; }

    /// <summary>Gets or sets the port thread priority.</summary>
    public ThreadPriority PortThreadPriority { get; set; }

    /// <summary>Gets or sets a value indicating whether restart job on pool enabled applies.</summary>
    public bool RestartJobOnPoolEnabled { get; set; }

    /// <summary>Gets or sets the restart job on pool timeout.</summary>
    public int RestartJobOnPoolTimeout { get; set; }

    /// <summary>Gets or sets the scheduler priority.</summary>
    public ThreadPriority SchedulerPriority { get; set; }

    /// <summary>Gets the sub system version.</summary>
    public byte SubSystemVersion { get; }

    /// <summary>Gets or sets a value indicating whether is delay initialized applies.</summary>
    protected bool IsDelayInitialized { get; set; }

    /// <summary>Performs the delete print queue operation.</summary>
    /// <param name="printQueue">The print queue.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool DeletePrintQueue(PrintQueue printQueue) => throw new NotSupportedException("PrintServer.DeletePrintQueue(PrintQueue) is not implemented by RPF yet.");

    /// <summary>Performs the delete print queue operation.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool DeletePrintQueue(string printQueueName) => throw new NotSupportedException("PrintServer.DeletePrintQueue(String) is not implemented by RPF yet.");

    /// <summary>Performs the commit operation.</summary>
    public override void Commit() => throw new NotSupportedException("PrintServer.Commit is not implemented by RPF yet.");

    /// <summary>Gets the print queue.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <returns>The print queue.</returns>
    public PrintQueue GetPrintQueue(string printQueueName) => throw new NotSupportedException("PrintServer.GetPrintQueue(String) is not implemented by RPF yet.");

    /// <summary>Gets the print queue.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <returns>The print queue.</returns>
    public PrintQueue GetPrintQueue(string printQueueName, string[] propertiesFilter) =>
        throw new NotSupportedException("PrintServer.GetPrintQueue(String, String[]) is not implemented by RPF yet.");

    /// <summary>Gets the print queues.</summary>
    /// <returns>The print queue collection.</returns>
    public PrintQueueCollection GetPrintQueues() => throw new NotSupportedException("PrintServer.GetPrintQueues() is not implemented by RPF yet.");

    /// <summary>Gets the print queues.</summary>
    /// <param name="enumerationFlag">The enumeration flag.</param>
    /// <returns>The print queue collection.</returns>
    public PrintQueueCollection GetPrintQueues(EnumeratedPrintQueueTypes[] enumerationFlag) =>
        throw new NotSupportedException("PrintServer.GetPrintQueues(EnumeratedPrintQueueTypes[]) is not implemented by RPF yet.");

    /// <summary>Gets the print queues.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <returns>The print queue collection.</returns>
    public PrintQueueCollection GetPrintQueues(PrintQueueIndexedProperty[] propertiesFilter) =>
        throw new NotSupportedException("PrintServer.GetPrintQueues(PrintQueueIndexedProperty[]) is not implemented by RPF yet.");

    /// <summary>Gets the print queues.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <param name="enumerationFlag">The enumeration flag.</param>
    /// <returns>The print queue collection.</returns>
    public PrintQueueCollection GetPrintQueues(PrintQueueIndexedProperty[] propertiesFilter, EnumeratedPrintQueueTypes[] enumerationFlag) =>
        throw new NotSupportedException("PrintServer.GetPrintQueues(PrintQueueIndexedProperty[], EnumeratedPrintQueueTypes[]) is not implemented by RPF yet.");

    /// <summary>Gets the print queues.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <returns>The print queue collection.</returns>
    public PrintQueueCollection GetPrintQueues(string[] propertiesFilter) => throw new NotSupportedException("PrintServer.GetPrintQueues(String[]) is not implemented by RPF yet.");

    /// <summary>Gets the print queues.</summary>
    /// <param name="propertiesFilter">The properties filter.</param>
    /// <param name="enumerationFlag">The enumeration flag.</param>
    /// <returns>The print queue collection.</returns>
    public PrintQueueCollection GetPrintQueues(string[] propertiesFilter, EnumeratedPrintQueueTypes[] enumerationFlag) =>
        throw new NotSupportedException("PrintServer.GetPrintQueues(String[], EnumeratedPrintQueueTypes[]) is not implemented by RPF yet.");

    /// <summary>Performs the install print queue operation.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="driverName">The driver name.</param>
    /// <param name="portNames">The port names.</param>
    /// <param name="printProcessorName">The print processor name.</param>
    /// <param name="initialParameters">The initial parameters.</param>
    /// <returns>The print queue.</returns>
    public PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintPropertyDictionary initialParameters) =>
        throw new NotSupportedException("PrintServer.InstallPrintQueue(String, String, String[], String, PrintPropertyDictionary) is not implemented by RPF yet.");

    /// <summary>Performs the install print queue operation.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="driverName">The driver name.</param>
    /// <param name="portNames">The port names.</param>
    /// <param name="printProcessorName">The print processor name.</param>
    /// <param name="printQueueAttributes">The print queue attributes.</param>
    /// <returns>The print queue.</returns>
    public PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintQueueAttributes printQueueAttributes) =>
        throw new NotSupportedException("PrintServer.InstallPrintQueue(String, String, String[], String, PrintQueueAttributes) is not implemented by RPF yet.");

    /// <summary>Performs the install print queue operation.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="driverName">The driver name.</param>
    /// <param name="portNames">The port names.</param>
    /// <param name="printProcessorName">The print processor name.</param>
    /// <param name="printQueueAttributes">The print queue attributes.</param>
    /// <param name="printQueueProperty">The print queue property.</param>
    /// <param name="printQueuePriority">The print queue priority.</param>
    /// <param name="printQueueDefaultPriority">The print queue default priority.</param>
    /// <returns>The print queue.</returns>
    public PrintQueue InstallPrintQueue(
        string printQueueName,
        string driverName,
        string[] portNames,
        string printProcessorName,
        PrintQueueAttributes printQueueAttributes,
        PrintQueueStringProperty printQueueProperty,
        int printQueuePriority,
        int printQueueDefaultPriority) =>
        throw new NotSupportedException("PrintServer.InstallPrintQueue(8 parameters) is not implemented by RPF yet.");

    /// <summary>Performs the install print queue operation.</summary>
    /// <param name="printQueueName">The print queue name.</param>
    /// <param name="driverName">The driver name.</param>
    /// <param name="portNames">The port names.</param>
    /// <param name="printProcessorName">The print processor name.</param>
    /// <param name="printQueueAttributes">The print queue attributes.</param>
    /// <param name="printQueueShareName">The print queue share name.</param>
    /// <param name="printQueueComment">The print queue comment.</param>
    /// <param name="printQueueLocation">The print queue location.</param>
    /// <param name="printQueueSeparatorFile">The print queue separator file.</param>
    /// <param name="printQueuePriority">The print queue priority.</param>
    /// <param name="printQueueDefaultPriority">The print queue default priority.</param>
    /// <returns>The print queue.</returns>
    public PrintQueue InstallPrintQueue(
        string printQueueName,
        string driverName,
        string[] portNames,
        string printProcessorName,
        PrintQueueAttributes printQueueAttributes,
        string printQueueShareName,
        string printQueueComment,
        string printQueueLocation,
        string printQueueSeparatorFile,
        int printQueuePriority,
        int printQueueDefaultPriority) =>
        throw new NotSupportedException("PrintServer.InstallPrintQueue(11 parameters) is not implemented by RPF yet.");

    /// <summary>Performs the refresh operation.</summary>
    public override void Refresh() => throw new NotSupportedException("PrintServer.Refresh is not implemented by RPF yet.");
}
