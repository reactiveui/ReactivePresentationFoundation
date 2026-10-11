// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintServer.cpp.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Printing.IndexedProperties;
using System.Printing.Spooling;
using System.Threading;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a print server: its settings and the print queues it hosts.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Design", "SST1472", Justification = "WPF declares these parameter lists.")]
public class PrintServer : PrintSystemObject
{
    /// <summary>The resource key of the failure to create or read a print server.</summary>
    private const string GenericFailure = "PrintSystemException.PrintServer.Generic";

    /// <summary>The resource key of the failure to write the settings of a print server.</summary>
    private const string CommitFailure = "PrintSystemException.PrintServer.Commit";

    /// <summary>The names of the settings of a print server, in the order WPF keeps them.</summary>
    private static readonly string[] PrimaryNames =
    [
        nameof(DefaultSpoolDirectory),
        nameof(PortThreadPriority),
        nameof(DefaultPortThreadPriority),
        nameof(SchedulerPriority),
        nameof(DefaultSchedulerPriority),
        nameof(BeepEnabled),
        nameof(NetPopup),
        nameof(EventLog),
        nameof(MajorVersion),
        nameof(MinorVersion),
        nameof(RestartJobOnPoolTimeout),
        nameof(RestartJobOnPoolEnabled),
    ];

    /// <summary>Ties the server to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>The print system the server belongs to.</summary>
    private readonly IPrintSpooler _spooler;

    /// <summary>The access the server is opened with.</summary>
    private readonly PrintSystemDesiredAccess _desiredAccess;

    /// <summary>Stores the names of the settings <see cref="Refresh"/> reads.</summary>
    private readonly string[] _refreshFilter;

    /// <summary>Stores the open server; null until it is first needed and after disposal.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The server is released in InternalDispose, the dispose method WPF gives print system objects.")]
    private IPrintSpoolerServer _server;

    /// <summary>Stores whether the print system, and not the caller, is assigning the name.</summary>
    private bool _isAssigningName;

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class for the print server of this machine.</summary>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer()
        : this(null, (string[])null, PrintSystemDesiredAccess.None, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class for the print server of this machine.</summary>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(PrintSystemDesiredAccess desiredAccess)
        : this(null, (string[])null, desiredAccess, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The name of the server, in the form \\server; null for the print server of this machine.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(string path)
        : this(path, (string[])null, PrintSystemDesiredAccess.None, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class and reads the named settings.</summary>
    /// <param name="path">The name of the server, in the form \\server; null for the print server of this machine.</param>
    /// <param name="propertiesFilter">The settings to read at once and on every <see cref="Refresh"/>.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(string path, PrintServerIndexedProperty[] propertiesFilter)
        : this(path, ConvertPropertyFilterToString(propertiesFilter), PrintSystemDesiredAccess.None, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class and reads the named settings.</summary>
    /// <param name="path">The name of the server, in the form \\server; null for the print server of this machine.</param>
    /// <param name="propertiesFilter">The settings to read at once and on every <see cref="Refresh"/>.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(string path, PrintServerIndexedProperty[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
        : this(path, ConvertPropertyFilterToString(propertiesFilter), desiredAccess, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The name of the server, in the form \\server; null for the print server of this machine.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(string path, PrintSystemDesiredAccess desiredAccess)
        : this(path, (string[])null, desiredAccess, true)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class and reads the named settings.</summary>
    /// <param name="path">The name of the server, in the form \\server; null for the print server of this machine.</param>
    /// <param name="propertiesFilter">The names of the settings to read at once and on every <see cref="Refresh"/>; null for all.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(string path, string[] propertiesFilter)
        : this(path, propertiesFilter, PrintSystemDesiredAccess.None, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class and reads the named settings.</summary>
    /// <param name="path">The name of the server, in the form \\server; null for the print server of this machine.</param>
    /// <param name="propertiesFilter">The names of the settings to read at once and on every <see cref="Refresh"/>; null for all.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public PrintServer(string path, string[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
        : this(path, propertiesFilter, desiredAccess, false)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class that names a server without contacting it.</summary>
    /// <param name="spooler">The print system the server belongs to.</param>
    /// <param name="path">The name of the server; null for the print server of this machine.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <remarks>WPF creates such a server for the queues it lists; the server is contacted when one of its settings is first read.</remarks>
    internal PrintServer(IPrintSpooler spooler, string path, PrintSystemDesiredAccess desiredAccess = PrintSystemDesiredAccess.None)
    {
        _spooler = spooler;
        _desiredAccess = desiredAccess;
        IsDelayInitialized = true;
        AddProperties();
        AssignName(path ?? spooler.LocalServerName);
        _refreshFilter = PrimaryNames;
    }

    /// <summary>Initializes a new instance of the <see cref="PrintServer"/> class.</summary>
    /// <param name="path">The name of the server; null for the print server of this machine.</param>
    /// <param name="propertiesFilter">The names of the settings to read; null for all.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <param name="isDelayInitialized">True to read the settings when one is first asked for.</param>
    private PrintServer(string path, string[] propertiesFilter, PrintSystemDesiredAccess desiredAccess, bool isDelayInitialized)
    {
        _spooler = PrintSpooler.Current;
        _desiredAccess = desiredAccess;
        IsDelayInitialized = isDelayInitialized;
        AddProperties();
        AssignName(path ?? _spooler.LocalServerName);
        _refreshFilter = FilterKnownNames(propertiesFilter);
        _ = OpenServer();
        if (isDelayInitialized)
        {
            return;
        }

        LoadAll();
    }

    /// <summary>Gets or sets a value indicating whether the server beeps when a remote job has an error.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public bool BeepEnabled
    {
        get
        {
            Fetch(nameof(BeepEnabled));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(BeepEnabled));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets the default priority of the port threads.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public ThreadPriority DefaultPortThreadPriority
    {
        get
        {
            Fetch(nameof(DefaultPortThreadPriority));
            return field;
        }

        internal set
        {
            var property = BeginSet(nameof(DefaultPortThreadPriority));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets the default priority of the scheduler thread.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public ThreadPriority DefaultSchedulerPriority
    {
        get
        {
            Fetch(nameof(DefaultSchedulerPriority));
            return field;
        }

        internal set
        {
            var property = BeginSet(nameof(DefaultSchedulerPriority));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets or sets the directory the server spools to.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public string DefaultSpoolDirectory
    {
        get
        {
            Fetch(nameof(DefaultSpoolDirectory));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(DefaultSpoolDirectory));
            if (string.Equals(field, value, StringComparison.Ordinal))
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets or sets the kinds of events the server logs.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public PrintServerEventLoggingTypes EventLog
    {
        get
        {
            Fetch(nameof(EventLog));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(EventLog));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets the major version of the print system.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public int MajorVersion
    {
        get
        {
            Fetch(nameof(MajorVersion));
            return field;
        }

        internal set
        {
            VerifyAccess();
            if (!PropertiesCollection.GetProperty(nameof(MajorVersion)).IsInternallyInitialized)
            {
                throw CreateNotSupported("PrintSystemException.PrintServer.MajorVersionCannotChange");
            }

            field = value;
        }
    }

    /// <summary>Gets the minor version of the print system.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public int MinorVersion
    {
        get
        {
            Fetch(nameof(MinorVersion));
            return field;
        }

        internal set
        {
            VerifyAccess();
            if (!PropertiesCollection.GetProperty(nameof(MinorVersion)).IsInternallyInitialized)
            {
                throw CreateNotSupported("PrintSystemException.PrintServer.MinorVersionCannotChange");
            }

            field = value;
        }
    }

    /// <summary>Gets the name of the server, in the form \\server.</summary>
    /// <exception cref="PrintServerException">Code assigned the name; only the print system names a server.</exception>
    public override string Name
    {
        get => base.Name;
        internal set
        {
            if (!_isAssigningName)
            {
                throw CreateNotSupported("PrintSystemException.PrintServer.NameCannotChange");
            }

            base.Name = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether the server notifies the user when a job is done.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public bool NetPopup
    {
        get
        {
            Fetch(nameof(NetPopup));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(NetPopup));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets or sets the priority of the port threads.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public ThreadPriority PortThreadPriority
    {
        get
        {
            Fetch(nameof(PortThreadPriority));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(PortThreadPriority));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets or sets a value indicating whether a job of a printer pool restarts on another port when its port is blocked.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public bool RestartJobOnPoolEnabled
    {
        get
        {
            Fetch(nameof(RestartJobOnPoolEnabled));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(RestartJobOnPoolEnabled));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets or sets the seconds after which a job of a printer pool restarts on another port.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public int RestartJobOnPoolTimeout
    {
        get
        {
            Fetch(nameof(RestartJobOnPoolTimeout));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(RestartJobOnPoolTimeout));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets or sets the priority of the scheduler thread.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    public ThreadPriority SchedulerPriority
    {
        get
        {
            Fetch(nameof(SchedulerPriority));
            return field;
        }

        set
        {
            var property = BeginSet(nameof(SchedulerPriority));
            if (field == value)
            {
                return;
            }

            field = value;
            property.Value = value;
        }
    }

    /// <summary>Gets the version of the operating system of the server. As in WPF no print server setting backs this value, so it is zero.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The settings cannot be read.</exception>
    public byte SubSystemVersion
    {
        get
        {
            Fetch(nameof(SubSystemVersion));
            return 0;
        }
    }

    /// <summary>Gets the print system the server belongs to.</summary>
    internal IPrintSpooler Spooler => _spooler;

    /// <summary>Gets or sets a value indicating whether the settings are read when one is first asked for.</summary>
    protected bool IsDelayInitialized { get; set; }

    /// <summary>Removes a print queue from the print system.</summary>
    /// <param name="printQueue">The queue to remove.</param>
    /// <returns>True when the queue was removed.</returns>
    public static bool DeletePrintQueue(PrintQueue printQueue)
    {
        ArgumentNullException.ThrowIfNull(printQueue);
        return DeletePrintQueue(printQueue.FullName);
    }

    /// <summary>Removes a print queue from the print system.</summary>
    /// <param name="printQueueName">The full name of the queue to remove.</param>
    /// <returns>True when the queue was removed; false when it does not exist or may not be removed.</returns>
    public static bool DeletePrintQueue(string printQueueName) => PrintQueue.Delete(printQueueName);

    /// <summary>Writes the changed settings to the print server.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintCommitAttributesException">A setting was refused; the exception lists the settings written and those not written.</exception>
    public override void Commit()
    {
        VerifyAccess();
        PrintSystemCommit.Write(this, PrimaryNames, static (server, property) => server.OpenServer().SetValue(property.Name, property.Value), CommitFailure);
    }

    /// <summary>Opens a print queue of the server.</summary>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <returns>The queue.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintQueueException">The server has no such queue.</exception>
    public PrintQueue GetPrintQueue(string printQueueName)
    {
        VerifyAccess();
        return new(this, printQueueName);
    }

    /// <summary>Opens a print queue of the server and reads the named properties.</summary>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="propertiesFilter">The names of the properties to read.</param>
    /// <returns>The queue.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintQueueException">The server has no such queue.</exception>
    public PrintQueue GetPrintQueue(string printQueueName, string[] propertiesFilter)
    {
        VerifyAccess();
        return new(this, printQueueName, propertiesFilter);
    }

    /// <summary>Lists the local print queues of the server.</summary>
    /// <returns>The queues.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection GetPrintQueues()
    {
        VerifyAccess();
        return new(this, PrintQueue.GetAllPropertiesFilter());
    }

    /// <summary>Lists the print queues of the server that are of the given kinds.</summary>
    /// <param name="enumerationFlag">The kinds; a queue must be of all of them.</param>
    /// <returns>The queues.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection GetPrintQueues(EnumeratedPrintQueueTypes[] enumerationFlag)
    {
        VerifyAccess();
        return new(this, PrintQueue.GetAllPropertiesFilter(), enumerationFlag);
    }

    /// <summary>Lists the local print queues of the server and reads the named properties of each.</summary>
    /// <param name="propertiesFilter">The properties to read.</param>
    /// <returns>The queues.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection GetPrintQueues(PrintQueueIndexedProperty[] propertiesFilter)
    {
        VerifyAccess();
        return new(this, PrintQueue.ConvertPropertyFilterToString(propertiesFilter));
    }

    /// <summary>Lists the print queues of the server that are of the given kinds and reads the named properties of each.</summary>
    /// <param name="propertiesFilter">The properties to read.</param>
    /// <param name="enumerationFlag">The kinds; a queue must be of all of them.</param>
    /// <returns>The queues.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection GetPrintQueues(PrintQueueIndexedProperty[] propertiesFilter, EnumeratedPrintQueueTypes[] enumerationFlag)
    {
        VerifyAccess();
        return new(this, PrintQueue.ConvertPropertyFilterToString(propertiesFilter), enumerationFlag);
    }

    /// <summary>Lists the local print queues of the server and reads the named properties of each.</summary>
    /// <param name="propertiesFilter">The names of the properties to read.</param>
    /// <returns>The queues.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection GetPrintQueues(string[] propertiesFilter)
    {
        VerifyAccess();
        return new(this, propertiesFilter);
    }

    /// <summary>Lists the print queues of the server that are of the given kinds and reads the named properties of each.</summary>
    /// <param name="propertiesFilter">The names of the properties to read.</param>
    /// <param name="enumerationFlag">The kinds; a queue must be of all of them.</param>
    /// <returns>The queues.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queues cannot be listed.</exception>
    public PrintQueueCollection GetPrintQueues(string[] propertiesFilter, EnumeratedPrintQueueTypes[] enumerationFlag)
    {
        VerifyAccess();
        return new(this, propertiesFilter, enumerationFlag);
    }

    /// <summary>Installs a print queue on the server with the settings of a property collection.</summary>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver of the queue.</param>
    /// <param name="portNames">The names of the ports of the queue.</param>
    /// <param name="printProcessorName">The name of the print processor of the queue.</param>
    /// <param name="initialParameters">The settings of the queue, as print queue properties.</param>
    /// <returns>The new queue; without a name, a driver or ports nothing is installed and the result is null.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queue cannot be installed.</exception>
    public PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintPropertyDictionary initialParameters)
    {
        VerifyAccess();
        return PrintQueue.InstallFromProperties(this, printQueueName, driverName, portNames, printProcessorName, initialParameters);
    }

    /// <summary>Installs a print queue on the server.</summary>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver of the queue.</param>
    /// <param name="portNames">The names of the ports of the queue.</param>
    /// <param name="printProcessorName">The name of the print processor of the queue.</param>
    /// <param name="printQueueAttributes">The attributes of the queue.</param>
    /// <returns>The new queue.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queue cannot be installed.</exception>
    /// <exception cref="PrintQueueException">Nothing was installed because the name, the driver or the ports are missing, and no such queue exists.</exception>
    public PrintQueue InstallPrintQueue(string printQueueName, string driverName, string[] portNames, string printProcessorName, PrintQueueAttributes printQueueAttributes)
    {
        VerifyAccess();
        return PrintQueue.Install(this, printQueueName, driverName, portNames, printProcessorName, new() { [PrintQueueValueNames.QueueAttributes] = printQueueAttributes });
    }

    /// <summary>Installs a print queue on the server with one text property and its priorities.</summary>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver of the queue.</param>
    /// <param name="portNames">The names of the ports of the queue.</param>
    /// <param name="printProcessorName">The name of the print processor of the queue.</param>
    /// <param name="printQueueAttributes">The attributes of the queue.</param>
    /// <param name="printQueueProperty">The comment, the location or the share name of the queue.</param>
    /// <param name="printQueuePriority">The priority of the queue.</param>
    /// <param name="printQueueDefaultPriority">The priority of new jobs.</param>
    /// <returns>The new queue.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queue cannot be installed, or the kind of the text property is unknown.</exception>
    /// <exception cref="PrintQueueException">Nothing was installed because the name, the driver or the ports are missing, and no such queue exists.</exception>
    public PrintQueue InstallPrintQueue(
        string printQueueName,
        string driverName,
        string[] portNames,
        string printProcessorName,
        PrintQueueAttributes printQueueAttributes,
        PrintQueueStringProperty printQueueProperty,
        int printQueuePriority,
        int printQueueDefaultPriority)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(printQueueProperty);
        var textName = printQueueProperty.Type switch
        {
            PrintQueueStringPropertyType.Location => PrintQueueValueNames.Location,
            PrintQueueStringPropertyType.Comment => PrintQueueValueNames.Comment,
            PrintQueueStringPropertyType.ShareName => PrintQueueValueNames.ShareName,
            _ => throw CreateException(new(PrintSpoolerError.InvalidParameter), PrintQueue.AddPrinterFailure),
        };
        return PrintQueue.Install(
            this,
            printQueueName,
            driverName,
            portNames,
            printProcessorName,
            new()
            {
                [PrintQueueValueNames.QueueAttributes] = printQueueAttributes,
                [textName] = printQueueProperty.Name,
                [PrintQueueValueNames.Priority] = printQueuePriority,
                [PrintQueueValueNames.DefaultPriority] = printQueueDefaultPriority,
            });
    }

    /// <summary>Installs a print queue on the server with its text properties and its priorities.</summary>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver of the queue.</param>
    /// <param name="portNames">The names of the ports of the queue.</param>
    /// <param name="printProcessorName">The name of the print processor of the queue.</param>
    /// <param name="printQueueAttributes">The attributes of the queue.</param>
    /// <param name="printQueueShareName">The name the queue is shared under.</param>
    /// <param name="printQueueComment">The comment of the queue.</param>
    /// <param name="printQueueLocation">The location of the queue.</param>
    /// <param name="printQueueSeparatorFile">The path of the separator page file of the queue.</param>
    /// <param name="printQueuePriority">The priority of the queue.</param>
    /// <param name="printQueueDefaultPriority">The priority of new jobs.</param>
    /// <returns>The new queue.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The queue cannot be installed.</exception>
    /// <exception cref="PrintQueueException">Nothing was installed because the name, the driver or the ports are missing, and no such queue exists.</exception>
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
        int printQueueDefaultPriority)
    {
        VerifyAccess();
        return PrintQueue.Install(
            this,
            printQueueName,
            driverName,
            portNames,
            printProcessorName,
            new()
            {
                [PrintQueueValueNames.QueueAttributes] = printQueueAttributes,
                [PrintQueueValueNames.ShareName] = printQueueShareName,
                [PrintQueueValueNames.Comment] = printQueueComment,
                [PrintQueueValueNames.Location] = printQueueLocation,
                [PrintQueueValueNames.SeparatorFile] = printQueueSeparatorFile,
                [PrintQueueValueNames.Priority] = printQueuePriority,
                [PrintQueueValueNames.DefaultPriority] = printQueueDefaultPriority,
            });
    }

    /// <summary>Reads the settings of the server from the print system again.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">A setting cannot be read.</exception>
    public override void Refresh()
    {
        VerifyAccess();
        foreach (var name in _refreshFilter)
        {
            Load(name, true);
        }
    }

    /// <summary>Converts a list of indexed properties to their names.</summary>
    /// <typeparam name="T">The enumeration of the properties.</typeparam>
    /// <param name="propertiesFilter">The properties.</param>
    /// <returns>The names.</returns>
    internal static string[] ConvertPropertyFilterToString<T>(T[] propertiesFilter)
        where T : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(propertiesFilter);
        var names = new string[propertiesFilter.Length];
        for (var index = 0; index < names.Length; index++)
        {
            names[index] = Enum.GetName(propertiesFilter[index]) ?? propertiesFilter[index].ToString();
        }

        return names;
    }

    /// <summary>Tells whether a property needs no read: the print system supplied its value, or the caller changed it and has not committed it.</summary>
    /// <param name="property">The property.</param>
    /// <returns>True when a read would add nothing or would discard a change.</returns>
    /// <remarks>WPF reads a property the caller changed but never read, and so loses the change; RPF keeps it until <see cref="Refresh"/>.</remarks>
    internal static bool IsKnown(PrintProperty property) => property.IsInitialized || property.IsDirty;

    /// <summary>Gets the open server, contacting the print system when the server was only named so far.</summary>
    /// <returns>The open server.</returns>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    internal IPrintSpoolerServer OpenServer()
    {
        if (_server is not null)
        {
            return _server;
        }

        try
        {
            return _server = _spooler.OpenServer(Name, _desiredAccess);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, GenericFailure);
        }
    }

    /// <summary>Creates the exception for an operation the print system refused.</summary>
    /// <param name="failure">The failure the print system reported.</param>
    /// <param name="resourceKey">The resource key of the message.</param>
    /// <returns>The exception to throw.</returns>
    internal PrintServerException CreateException(Win32Exception failure, string resourceKey) =>
        new(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), resourceKey, Name, failure);

    /// <summary>Fails when the calling thread is not the thread that created the server.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    internal void VerifyAccess() => _access.VerifyAccess();

    /// <summary>Adds the properties of a derived server to the property collection.</summary>
    /// <param name="property">The property, linked to the member that holds its value.</param>
    internal void AddProperty(PrintProperty property) => PropertiesCollection.Add(property);

    /// <summary>Reads a setting when the print system has not supplied it yet; the first read loads all settings of a delay-initialized server.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    internal void Fetch(string name)
    {
        VerifyAccess();
        if (IsDelayInitialized)
        {
            LoadAll();
        }

        Load(name, false);
    }

    /// <inheritdoc/>
    protected override void InternalDispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        try
        {
            if (disposing)
            {
                _server?.Dispose();
                _server = null;
            }
        }
        finally
        {
            try
            {
                base.InternalDispose(disposing);
            }
            finally
            {
                IsDisposed = true;
            }
        }
    }

    /// <summary>Prepares the assignment of a setting: when the caller assigns a setting that was never read, its current value is read first.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The property of the setting.</returns>
    /// <remarks>WPF compares the new value with a value it never read, and so ignores an assignment of the default of the type; RPF reads the value first.</remarks>
    private protected PrintProperty BeginSet(string name)
    {
        VerifyAccess();
        var property = PropertiesCollection.GetProperty(name);
        if (!property.IsInternallyInitialized)
        {
            Fetch(name);
        }

        return property;
    }

    /// <summary>Reads one setting from the print system.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="force">True to read a setting the print system already supplied.</param>
    /// <exception cref="PrintServerException">The setting cannot be read.</exception>
    private protected virtual void Load(string name, bool force)
    {
        if (Array.IndexOf(PrimaryNames, name) < 0 || PropertiesCollection.GetProperty(name) is not { } property || (!force && IsKnown(property)))
        {
            return;
        }

        try
        {
            property.Load(OpenServer().GetValue(name));
        }
        catch (Win32Exception failure)
        {
            // A print server that does not know the pop-up setting reports an invalid parameter; WPF leaves the value alone then.
            if (string.Equals(name, nameof(NetPopup), StringComparison.Ordinal) && failure.NativeErrorCode == PrintSpoolerError.InvalidParameter)
            {
                return;
            }

            throw CreateException(failure, GenericFailure);
        }
    }

    /// <summary>Keeps the names of a filter that are print server settings.</summary>
    /// <param name="propertiesFilter">The filter; null for all settings.</param>
    /// <returns>The names of the settings to read.</returns>
    private static string[] FilterKnownNames(string[] propertiesFilter)
    {
        if (propertiesFilter is null)
        {
            return PrimaryNames;
        }

        List<string> known = [];
        foreach (var name in propertiesFilter)
        {
            if (Array.IndexOf(PrimaryNames, name) >= 0 || string.Equals(name, nameof(Name), StringComparison.Ordinal))
            {
                known.Add(name);
            }
        }

        return [.. known];
    }

    /// <summary>Adds the properties of the settings to the property collection, each linked to the member that holds its value.</summary>
    private void AddProperties()
    {
        var properties = PropertiesCollection;
        properties.Add(new PrintStringProperty(nameof(DefaultSpoolDirectory)) { ValueChanged = value => DefaultSpoolDirectory = (string)value });
        properties.Add(new PrintThreadPriorityProperty(nameof(PortThreadPriority)) { ValueChanged = value => PortThreadPriority = (ThreadPriority)value });
        properties.Add(new PrintThreadPriorityProperty(nameof(DefaultPortThreadPriority)) { ValueChanged = value => DefaultPortThreadPriority = (ThreadPriority)value });
        properties.Add(new PrintThreadPriorityProperty(nameof(SchedulerPriority)) { ValueChanged = value => SchedulerPriority = (ThreadPriority)value });
        properties.Add(new PrintThreadPriorityProperty(nameof(DefaultSchedulerPriority)) { ValueChanged = value => DefaultSchedulerPriority = (ThreadPriority)value });
        properties.Add(new PrintBooleanProperty(nameof(BeepEnabled)) { ValueChanged = value => BeepEnabled = (bool)value });
        properties.Add(new PrintBooleanProperty(nameof(NetPopup)) { ValueChanged = value => NetPopup = (bool)value });
        properties.Add(new PrintServerLoggingProperty(nameof(EventLog)) { ValueChanged = value => EventLog = (PrintServerEventLoggingTypes)value });
        properties.Add(new PrintInt32Property(nameof(MajorVersion)) { ValueChanged = value => MajorVersion = (int)value });
        properties.Add(new PrintInt32Property(nameof(MinorVersion)) { ValueChanged = value => MinorVersion = (int)value });
        properties.Add(new PrintInt32Property(nameof(RestartJobOnPoolTimeout)) { ValueChanged = value => RestartJobOnPoolTimeout = (int)value });
        properties.Add(new PrintBooleanProperty(nameof(RestartJobOnPoolEnabled)) { ValueChanged = value => RestartJobOnPoolEnabled = (bool)value });
    }

    /// <summary>Stores the name the print system gives the server.</summary>
    /// <param name="name">The name of the server.</param>
    private void AssignName(string name)
    {
        _isAssigningName = true;
        try
        {
            PropertiesCollection.GetProperty(nameof(Name)).Load(name);
        }
        finally
        {
            _isAssigningName = false;
        }
    }

    /// <summary>Reads every setting of the refresh filter the print system has not supplied yet.</summary>
    /// <exception cref="PrintServerException">A setting cannot be read.</exception>
    private void LoadAll()
    {
        foreach (var name in _refreshFilter)
        {
            Load(name, false);
        }

        IsDelayInitialized = false;
    }

    /// <summary>Creates the exception for a value only the print system may assign.</summary>
    /// <param name="resourceKey">The resource key of the message.</param>
    /// <returns>The exception to throw.</returns>
    private PrintServerException CreateNotSupported(string resourceKey) =>
        new(PrinterHResult.HResultFromWin32(PrintSpoolerError.NotSupported), resourceKey, Name);
}
