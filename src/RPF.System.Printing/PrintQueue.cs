// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/PrintQueue.cpp.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Printing.IndexedProperties;
using System.Printing.Interop;
using System.Printing.Spooling;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents a print queue: its settings, its status and the printer it prints to.</summary>
[SuppressMessage("Style", "SST1419", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Style", "RCS1043", Justification = "The second part builds only in the framework-dependent project.")]
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
[SuppressMessage("Naming", "CA1716", Justification = "WPF declares these member names.")]
[SuppressMessage("Naming", "CA1711", Justification = "WPF declares this type name.")]
public partial class PrintQueue : PrintSystemObject
{
    /// <summary>The resource key of the failure to install a print queue.</summary>
    internal const string AddPrinterFailure = "PrintSystemException.PrintServer.AddPrinter";

    /// <summary>The name of the property that tells whether the queue takes XPS documents.</summary>
    private const string IsXpsEnabled = nameof(IsXpsEnabled);

    /// <summary>The resource key of the failure to read the properties of a print queue.</summary>
    private const string PopulateFailure = "PrintSystemException.PrintQueue.Populate";

    /// <summary>The names of the properties of a print queue, in the order WPF keeps them.</summary>
    private static readonly string[] PrimaryNames =
    [
        nameof(ShareName),
        nameof(Comment),
        nameof(Location),
        nameof(Description),
        nameof(Priority),
        nameof(DefaultPriority),
        nameof(StartTimeOfDay),
        nameof(UntilTimeOfDay),
        nameof(AveragePagesPerMinute),
        nameof(NumberOfJobs),
        nameof(QueueAttributes),
        nameof(QueueDriver),
        nameof(QueuePort),
        nameof(QueuePrintProcessor),
        nameof(HostingPrintServer),
        nameof(QueueStatus),
        nameof(SeparatorFile),
        nameof(DefaultPrintTicket),
        nameof(UserPrintTicket),
        IsXpsEnabled,
    ];

    /// <summary>The names <see cref="Commit"/> looks at: the name of the queue and its properties.</summary>
    private static readonly string[] CommitNames = [nameof(Name), .. PrimaryNames];

    /// <summary>Ties the queue to the thread that created it.</summary>
    private readonly PrintSystemThreadAffinity _access = new();

    /// <summary>Stores the names of the properties <see cref="Refresh"/> reads.</summary>
    private readonly List<string> _refreshFilter = [];

    /// <summary>Stores the open queue; null after disposal.</summary>
    [SuppressMessage("Usage", "CA2213", Justification = "The queue is released in InternalDispose, the dispose method WPF gives print system objects.")]
    private IPrintSpoolerQueue _queue;

    /// <summary>Stores the server the queue is on.</summary>
    private PrintServer _hostingPrintServer;

    /// <summary>Stores the name of the queue on the local server, or its path on another server.</summary>
    private string _fullName;

    /// <summary>Stores the settings of the next print job; created when first asked for.</summary>
    private PrintJobSettings _currentJobSettings;

    /// <summary>Stores the name the queue is shared under.</summary>
    private string _shareName;

    /// <summary>Stores the comment.</summary>
    private string _comment;

    /// <summary>Stores the location.</summary>
    private string _location;

    /// <summary>Stores the description.</summary>
    private string _description;

    /// <summary>Stores the path of the separator page file.</summary>
    private string _separatorFile;

    /// <summary>Stores the priority of the queue.</summary>
    private int _priority;

    /// <summary>Stores the priority of new jobs.</summary>
    private int _defaultPriority;

    /// <summary>Stores the first minute of the day the queue prints.</summary>
    private int _startTimeOfDay;

    /// <summary>Stores the last minute of the day the queue prints.</summary>
    private int _untilTimeOfDay;

    /// <summary>Stores the speed of the printer.</summary>
    private int _averagePagesPerMinute;

    /// <summary>Stores the number of jobs in the queue.</summary>
    private int _numberOfJobs;

    /// <summary>Stores the attributes of the queue.</summary>
    private PrintQueueAttributes _attributes;

    /// <summary>Stores the status of the queue.</summary>
    private PrintQueueStatus _status;

    /// <summary>Stores the driver of the queue.</summary>
    private PrintDriver _queueDriver;

    /// <summary>Stores the port of the queue.</summary>
    private PrintPort _queuePort;

    /// <summary>Stores the print processor of the queue.</summary>
    private PrintProcessor _queuePrintProcessor;

    /// <summary>Stores the print ticket with the defaults of the queue.</summary>
    private PrintTicket _defaultPrintTicket;

    /// <summary>Stores the print ticket with the defaults of the user.</summary>
    private PrintTicket _userPrintTicket;

    /// <summary>Stores the markup of the queue defaults when they were read or assigned, to notice a ticket changed in place.</summary>
    private byte[] _defaultTicketSnapshot;

    /// <summary>Stores the markup of the user defaults when they were read or assigned, to notice a ticket changed in place.</summary>
    private byte[] _userTicketSnapshot;

    /// <summary>Stores whether the queue takes XPS documents without conversion.</summary>
    private bool _isXpsDevice;

    /// <summary>Stores whether the print job in progress was canceled.</summary>
    private bool _printingIsCancelled;

    /// <summary>Stores whether the queue is used from partially trusted code.</summary>
    private bool _inPartialTrust;

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads all its properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <exception cref="PrintQueueException">The server has no such queue.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName)
        : this(printServer, printQueueName, 1, null, PrintSystemDesiredAccess.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads all its properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="printSchemaVersion">The version of the Print Schema the caller uses.</param>
    /// <exception cref="PrintQueueException">The server has no such queue.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, int printSchemaVersion)
        : this(printServer, printQueueName, printSchemaVersion, null, PrintSystemDesiredAccess.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads all its properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="printSchemaVersion">The version of the Print Schema the caller uses.</param>
    /// <param name="desiredAccess">The access to open the queue with.</param>
    /// <exception cref="PrintQueueException">The server has no such queue, or refuses the access.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, int printSchemaVersion, PrintSystemDesiredAccess desiredAccess)
        : this(printServer, printQueueName, printSchemaVersion, null, desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads the named properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="propertyFilter">The properties to read at once and on every <see cref="Refresh"/>.</param>
    /// <exception cref="PrintQueueException">The server has no such queue.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, PrintQueueIndexedProperty[] propertyFilter)
        : this(printServer, printQueueName, 1, ConvertPropertyFilterToString(propertyFilter), PrintSystemDesiredAccess.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads the named properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="propertyFilter">The properties to read at once and on every <see cref="Refresh"/>.</param>
    /// <param name="desiredAccess">The access to open the queue with.</param>
    /// <exception cref="PrintQueueException">The server has no such queue, or refuses the access.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, PrintQueueIndexedProperty[] propertyFilter, PrintSystemDesiredAccess desiredAccess)
        : this(printServer, printQueueName, 1, ConvertPropertyFilterToString(propertyFilter), desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads all its properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="desiredAccess">The access to open the queue with.</param>
    /// <exception cref="PrintQueueException">The server has no such queue, or refuses the access.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, PrintSystemDesiredAccess desiredAccess)
        : this(printServer, printQueueName, 1, null, desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads the named properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="propertyFilter">The names of the properties to read at once and on every <see cref="Refresh"/>; null for all.</param>
    /// <exception cref="PrintQueueException">The server has no such queue.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, string[] propertyFilter)
        : this(printServer, printQueueName, 1, propertyFilter, PrintSystemDesiredAccess.None)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class and reads the named properties.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="propertyFilter">The names of the properties to read at once and on every <see cref="Refresh"/>; null for all.</param>
    /// <param name="desiredAccess">The access to open the queue with.</param>
    /// <exception cref="PrintQueueException">The server has no such queue, or refuses the access.</exception>
    public PrintQueue(PrintServer printServer, string printQueueName, string[] propertyFilter, PrintSystemDesiredAccess desiredAccess)
        : this(printServer, printQueueName, 1, propertyFilter, desiredAccess)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PrintQueue"/> class.</summary>
    /// <param name="printServer">The server the queue is on.</param>
    /// <param name="printQueueName">The name of the queue.</param>
    /// <param name="printSchemaVersion">The version of the Print Schema the caller uses.</param>
    /// <param name="propertyFilter">The names of the properties to read; null for all.</param>
    /// <param name="desiredAccess">The access to open the queue with.</param>
    private PrintQueue(PrintServer printServer, string printQueueName, int printSchemaVersion, string[] propertyFilter, PrintSystemDesiredAccess desiredAccess)
    {
        ArgumentNullException.ThrowIfNull(printServer);
        _hostingPrintServer = printServer;
        ClientPrintSchemaVersion = printSchemaVersion;
        AddProperties();
        PropertiesCollection.GetProperty(nameof(Name)).Load(printQueueName);
        var queueName = base.Name;
        _fullName = PrintQueuePath.GetFullName(printServer.Spooler, printServer.Name, queueName);
        try
        {
            _queue = printServer.OpenServer().OpenQueue(queueName ?? string.Empty, desiredAccess);
            _refreshFilter.AddRange(propertyFilter ?? PrimaryNames);
            Populate(true);
        }
        catch (Win32Exception failure)
        {
            _queue?.Dispose();
            _queue = null;
            throw CreateException(failure, PopulateFailure);
        }
    }

    /// <summary>Gets the highest version of the Print Schema the print system understands.</summary>
    public static int MaxPrintSchemaVersion => PrintTicketConverter.MaxPrintSchemaVersion;

    /// <summary>Gets the number of pages the printer prints per minute.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual int AveragePagesPerMinute
    {
        get
        {
            Fetch(nameof(AveragePagesPerMinute));
            return _averagePagesPerMinute;
        }
    }

    /// <summary>Gets the version of the Print Schema the caller uses.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    public int ClientPrintSchemaVersion
    {
        get
        {
            VerifyAccess();
            return field;
        }
    }

    /// <summary>Gets or sets the comment of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual string Comment
    {
        get
        {
            Fetch(nameof(Comment));
            return _comment;
        }

        set => StoreText(nameof(Comment), ref _comment, value);
    }

    /// <summary>Gets the settings of the next print job, starting with the print ticket of the user.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    public PrintJobSettings CurrentJobSettings
    {
        get
        {
            VerifyAccess();
            return _currentJobSettings ??= new(UserPrintTicket);
        }
    }

    /// <summary>Gets or sets the print ticket with the defaults of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual PrintTicket DefaultPrintTicket
    {
        get
        {
            Fetch(nameof(DefaultPrintTicket));
            return _defaultPrintTicket;
        }

        set => StoreTicket(nameof(DefaultPrintTicket), ref _defaultPrintTicket, ref _defaultTicketSnapshot, value);
    }

    /// <summary>Gets or sets the priority of new jobs.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual int DefaultPriority
    {
        get
        {
            Fetch(nameof(DefaultPriority));
            return _defaultPriority;
        }

        set => StoreNumber(nameof(DefaultPriority), ref _defaultPriority, value);
    }

    /// <summary>Gets the description of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual string Description
    {
        get
        {
            Fetch(nameof(Description));
            return _description;
        }
    }

    /// <summary>Gets the name of the queue on the local server, or its path on another server.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    public string FullName
    {
        get
        {
            VerifyAccess();
            return _fullName;
        }
    }

    /// <summary>Gets the server the queue is on.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    public virtual PrintServer HostingPrintServer
    {
        get
        {
            VerifyAccess();
            return _hostingPrintServer;
        }

        protected set
        {
            VerifyAccess();
            if (ReferenceEquals(_hostingPrintServer, value))
            {
                return;
            }

            _hostingPrintServer = value;
            LoadObject(nameof(HostingPrintServer), value);
        }
    }

    /// <summary>Gets or sets a value indicating whether the queue is used from partially trusted code.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    public bool InPartialTrust
    {
        get
        {
            VerifyAccess();
            return _inPartialTrust;
        }

        set
        {
            VerifyAccess();
            _inPartialTrust = value;
        }
    }

    /// <summary>Gets a value indicating whether the queue takes XPS documents without conversion.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The printer cannot be asked.</exception>
    public bool IsXpsDevice
    {
        get
        {
            VerifyAccess();
            var property = PropertiesCollection.GetProperty(IsXpsEnabled);
            if (property.IsInitialized)
            {
                return _isXpsDevice;
            }

            try
            {
                _isXpsDevice = Queue.IsXpsDevice;
            }
            catch (Win32Exception failure)
            {
                throw CreateException(failure, "PrintSystemException.PrintQueue.XpsDeviceQuery");
            }

            property.Load(_isXpsDevice);
            return _isXpsDevice;
        }
    }

    /// <summary>Gets or sets the location of the printer.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual string Location
    {
        get
        {
            Fetch(nameof(Location));
            return _location;
        }

        set => StoreText(nameof(Location), ref _location, value);
    }

    /// <summary>Gets the name of the queue.</summary>
    public override string Name
    {
        get => base.Name;
        internal set
        {
            // A path names a queue on a server; the queue keeps the part after the server.
            var name = PrintQueuePath.TrySplit(value, out _, out var queueName) ? queueName : value;
            if (string.Equals(base.Name, name, StringComparison.Ordinal))
            {
                return;
            }

            base.Name = name;
            var property = PropertiesCollection.GetProperty(nameof(Name));
            if (string.Equals((string)property.Value, name, StringComparison.Ordinal))
            {
                return;
            }

            property.Value = name;
        }
    }

    /// <summary>Gets the number of jobs in the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual int NumberOfJobs
    {
        get
        {
            Fetch(nameof(NumberOfJobs));
            return _numberOfJobs;
        }
    }

    /// <summary>Gets or sets a value indicating whether the print job in progress was canceled.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    public bool PrintingIsCancelled
    {
        get
        {
            VerifyAccess();
            return _printingIsCancelled;
        }

        set
        {
            VerifyAccess();
            _printingIsCancelled = value;
        }
    }

    /// <summary>Gets or sets the priority of the queue among the queues of its printer.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual int Priority
    {
        get
        {
            Fetch(nameof(Priority));
            return _priority;
        }

        set => StoreNumber(nameof(Priority), ref _priority, value);
    }

    /// <summary>Gets the attributes of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public PrintQueueAttributes QueueAttributes
    {
        get
        {
            Fetch(nameof(QueueAttributes));
            return _attributes;
        }
    }

    /// <summary>Gets or sets the driver of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual PrintDriver QueueDriver
    {
        get
        {
            Fetch(nameof(QueueDriver));
            return _queueDriver;
        }

        set => StoreObject(nameof(QueueDriver), ref _queueDriver, value);
    }

    /// <summary>Gets or sets the port of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual PrintPort QueuePort
    {
        get
        {
            Fetch(nameof(QueuePort));
            return _queuePort;
        }

        set => StoreObject(nameof(QueuePort), ref _queuePort, value);
    }

    /// <summary>Gets or sets the print processor of the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual PrintProcessor QueuePrintProcessor
    {
        get
        {
            Fetch(nameof(QueuePrintProcessor));
            return _queuePrintProcessor;
        }

        set => StoreObject(nameof(QueuePrintProcessor), ref _queuePrintProcessor, value);
    }

    /// <summary>Gets the status of the queue and of its printer.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public PrintQueueStatus QueueStatus
    {
        get
        {
            Fetch(nameof(QueueStatus));
            return _status;
        }
    }

    /// <summary>Gets or sets the path of the file printed between jobs.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual string SeparatorFile
    {
        get
        {
            Fetch(nameof(SeparatorFile));
            return _separatorFile;
        }

        set => StoreText(nameof(SeparatorFile), ref _separatorFile, value);
    }

    /// <summary>Gets or sets the name the queue is shared under. A name shares the queue and null stops sharing it, on the next <see cref="Commit"/>.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual string ShareName
    {
        get
        {
            Fetch(nameof(ShareName));
            return _shareName;
        }

        set
        {
            VerifyAccess();
            var property = PropertiesCollection.GetProperty(nameof(ShareName));
            if (property.IsInternallyInitialized)
            {
                // The print system supplies the name; the property already holds it.
                _shareName = value;
                return;
            }

            AssignShareName(property, value);
        }
    }

    /// <summary>Gets or sets the first minute of the day, in coordinated universal time, at which the queue prints.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual int StartTimeOfDay
    {
        get
        {
            Fetch(nameof(StartTimeOfDay));
            return _startTimeOfDay;
        }

        set => StoreNumber(nameof(StartTimeOfDay), ref _startTimeOfDay, value);
    }

    /// <summary>Gets or sets the last minute of the day, in coordinated universal time, at which the queue prints.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual int UntilTimeOfDay
    {
        get
        {
            Fetch(nameof(UntilTimeOfDay));
            return _untilTimeOfDay;
        }

        set => StoreNumber(nameof(UntilTimeOfDay), ref _untilTimeOfDay, value);
    }

    /// <summary>Gets or sets the print ticket with the defaults of the current user.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The value cannot be read.</exception>
    public virtual PrintTicket UserPrintTicket
    {
        get
        {
            Fetch(nameof(UserPrintTicket));
            return _userPrintTicket;
        }

        set => StoreTicket(nameof(UserPrintTicket), ref _userPrintTicket, ref _userTicketSnapshot, value);
    }

    /// <summary>Gets or sets a value indicating whether the print job in progress was canceled, for the stream of the job, which may write from another thread.</summary>
    internal bool IsPrintingCancelled
    {
        get => Volatile.Read(ref _printingIsCancelled);
        set => Volatile.Write(ref _printingIsCancelled, value);
    }

    /// <summary>Gets the open queue.</summary>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    internal IPrintSpoolerQueue Queue => _queue ?? throw new ObjectDisposedException(nameof(PrintQueue));

    /// <summary>Gets the kind of document the queue wants its pages in when a page writer is available.</summary>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    internal PrintPageDocumentFormat PageDocumentFormat => Queue.PageDocumentFormat;

    /// <summary>Gets a value indicating whether the print system of the queue takes an XPS document as it is, converting it for the printer itself if it must.</summary>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    internal bool TakesXpsDocuments => Queue.PageDocumentFormat != PrintPageDocumentFormat.Pdf;

    /// <summary>Writes the changed properties to the print system.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintCommitAttributesException">A property was refused; the exception lists the properties written and those not written.</exception>
    public override void Commit()
    {
        VerifyAccess();
        MarkChangedTicket(nameof(UserPrintTicket), _userPrintTicket, ref _userTicketSnapshot);
        MarkChangedTicket(nameof(DefaultPrintTicket), _defaultPrintTicket, ref _defaultTicketSnapshot);
        PrintSystemCommit.Write(
            this,
            CommitNames,
            static (queue, property) => queue.Queue.SetValue(property.Name, Unwrap(property.Value)),
            "PrintSystemException.PrintQueue.Commit");
        _fullName = PrintQueuePath.GetFullName(_hostingPrintServer.Spooler, _hostingPrintServer.Name, Name);
    }

    /// <summary>Stops the queue from printing its jobs.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The print system refused, for example because the queue was not opened to administer it.</exception>
    public virtual void Pause() => Control(PrintQueueCommand.Pause, "PrintSystemException.PrintQueue.Pause");

    /// <summary>Removes all jobs from the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The print system refused, for example because the queue was not opened to administer it.</exception>
    public virtual void Purge() => Control(PrintQueueCommand.Purge, "PrintSystemException.PrintQueue.Purge");

    /// <summary>Reads the properties of the queue from the print system again; changes that were not committed are lost.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">A property cannot be read.</exception>
    public override void Refresh()
    {
        VerifyAccess();
        try
        {
            Populate(true);
            _fullName = PrintQueuePath.GetFullName(_hostingPrintServer.Spooler, _hostingPrintServer.Name, Name);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, "PrintSystemException.PrintQueue.Refresh");
        }
    }

    /// <summary>Lets a paused queue print again.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintQueueException">The print system refused, for example because the queue was not opened to administer it.</exception>
    public virtual void Resume() => Control(PrintQueueCommand.Resume, "PrintSystemException.PrintQueue.Resume");

    /// <summary>Gets the names of all properties of a print queue.</summary>
    /// <returns>The name property and the properties of the queue.</returns>
    internal static string[] GetAllPropertiesFilter() => [.. CommitNames];

    /// <summary>Converts a list of indexed properties to their names.</summary>
    /// <param name="propertiesFilter">The properties.</param>
    /// <returns>The names.</returns>
    internal static string[] ConvertPropertyFilterToString(PrintQueueIndexedProperty[] propertiesFilter) => PrintServer.ConvertPropertyFilterToString(propertiesFilter);

    /// <summary>Installs a print queue on a server and opens it.</summary>
    /// <param name="printServer">The server.</param>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver.</param>
    /// <param name="portNames">The names of the ports.</param>
    /// <param name="printProcessorName">The name of the print processor.</param>
    /// <param name="values">The other settings of the queue, by the names of <see cref="PrintQueueValueNames"/>.</param>
    /// <returns>The queue. As in WPF nothing is installed without a name, a driver and ports; the queue is then only opened.</returns>
    /// <exception cref="PrintServerException">The queue cannot be installed.</exception>
    /// <exception cref="PrintQueueException">The queue cannot be opened.</exception>
    internal static PrintQueue Install(
        PrintServer printServer,
        string printQueueName,
        string driverName,
        string[] portNames,
        string printProcessorName,
        Dictionary<string, object> values)
    {
        if (printQueueName is not null && driverName is not null && portNames is not null)
        {
            AddToServer(printServer, printQueueName, driverName, portNames, printProcessorName, values);
        }

        return new(printServer, printQueueName);
    }

    /// <summary>Installs a print queue on a server with the settings of a property collection and opens it to administer it.</summary>
    /// <param name="printServer">The server.</param>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver.</param>
    /// <param name="portNames">The names of the ports.</param>
    /// <param name="printProcessorName">The name of the print processor.</param>
    /// <param name="initialParameters">The other settings of the queue, as print queue properties.</param>
    /// <returns>The queue; null when the name, the driver or the ports are missing.</returns>
    /// <exception cref="PrintServerException">The queue cannot be installed.</exception>
    internal static PrintQueue InstallFromProperties(
        PrintServer printServer,
        string printQueueName,
        string driverName,
        string[] portNames,
        string printProcessorName,
        PrintPropertyDictionary initialParameters)
    {
        ArgumentNullException.ThrowIfNull(initialParameters);
        if (printQueueName is null || driverName is null || portNames is null)
        {
            return null;
        }

        Dictionary<string, object> values = [with(StringComparer.Ordinal)];
        foreach (DictionaryEntry entry in initialParameters)
        {
            if (entry.Value is not PrintProperty { Value: not null } property)
            {
                continue;
            }

            var isIdentity = string.Equals(property.Name, nameof(HostingPrintServer), StringComparison.Ordinal) || string.Equals(property.Name, nameof(Name), StringComparison.Ordinal);
            if (!isIdentity)
            {
                values[property.Name] = Unwrap(property.Value);
            }
        }

        AddToServer(printServer, printQueueName, driverName, portNames, printProcessorName, values);
        return new(printServer, printQueueName, PrintSystemDesiredAccess.AdministratePrinter);
    }

    /// <summary>Removes a print queue from the print system.</summary>
    /// <param name="printQueueName">The name of the queue on the local server, or its path on another server.</param>
    /// <returns>True when the queue was removed; false when it does not exist or may not be removed.</returns>
    internal static bool Delete(string printQueueName)
    {
        var hasServer = PrintQueuePath.TrySplit(printQueueName, out var serverName, out var queueName);
        try
        {
            using var server = PrintSpooler.Current.OpenServer(hasServer ? serverName : null, PrintSystemDesiredAccess.None);
            using var queue = server.OpenQueue((hasServer ? queueName : printQueueName) ?? string.Empty, PrintSystemDesiredAccess.AdministratePrinter);
            return queue.Delete();
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    /// <summary>Fails when the calling thread is not the thread that created the queue.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    internal void VerifyAccess() => _access.VerifyAccess();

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
                _queue?.Dispose();
                _queue = null;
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

    /// <summary>Adds a queue to a server.</summary>
    /// <param name="printServer">The server.</param>
    /// <param name="printQueueName">The name of the new queue.</param>
    /// <param name="driverName">The name of the driver.</param>
    /// <param name="portNames">The names of the ports.</param>
    /// <param name="printProcessorName">The name of the print processor.</param>
    /// <param name="values">The other settings of the queue.</param>
    /// <exception cref="PrintServerException">The queue cannot be installed.</exception>
    private static void AddToServer(
        PrintServer printServer,
        string printQueueName,
        string driverName,
        string[] portNames,
        string printProcessorName,
        Dictionary<string, object> values)
    {
        values[PrintQueueValueNames.QueueDriver] = driverName;
        values[PrintQueueValueNames.QueuePort] = string.Join(',', portNames);
        values[PrintQueueValueNames.QueuePrintProcessor] = printProcessorName;
        try
        {
            printServer.OpenServer().AddQueue(printQueueName, values);
        }
        catch (Win32Exception failure)
        {
            throw printServer.CreateException(failure, AddPrinterFailure);
        }
    }

    /// <summary>Turns the value of a property into the value the print system keeps: a driver, a port and a print processor go by their names.</summary>
    /// <param name="value">The value of the property.</param>
    /// <returns>The value for the print system.</returns>
    private static object Unwrap(object value) => value is PrintSystemObject item and (PrintDriver or PrintPort or PrintProcessor) ? item.Name : value;

    /// <summary>Reads the markup of a print ticket.</summary>
    /// <param name="ticket">The ticket; may be null.</param>
    /// <returns>The markup; empty for no ticket.</returns>
    private static byte[] Snapshot(PrintTicket ticket)
    {
        if (ticket is null)
        {
            return [];
        }

        using var stream = ticket.GetXmlStream();
        return stream.ToArray();
    }

    /// <summary>Adds the properties of the queue to the property collection, each linked to the field that holds its value.</summary>
    private void AddProperties()
    {
        var properties = PropertiesCollection;
        properties.Add(new PrintStringProperty(nameof(ShareName)) { ValueChanged = value => ShareName = (string)value });
        properties.Add(new PrintStringProperty(nameof(Comment)) { ValueChanged = value => _comment = (string)value });
        properties.Add(new PrintStringProperty(nameof(Location)) { ValueChanged = value => _location = (string)value });
        properties.Add(new PrintStringProperty(nameof(Description)) { ValueChanged = value => _description = (string)value });
        properties.Add(new PrintInt32Property(nameof(Priority)) { ValueChanged = value => _priority = (int)value });
        properties.Add(new PrintInt32Property(nameof(DefaultPriority)) { ValueChanged = value => _defaultPriority = (int)value });
        properties.Add(new PrintInt32Property(nameof(StartTimeOfDay)) { ValueChanged = value => _startTimeOfDay = (int)value });
        properties.Add(new PrintInt32Property(nameof(UntilTimeOfDay)) { ValueChanged = value => _untilTimeOfDay = (int)value });
        properties.Add(new PrintInt32Property(nameof(AveragePagesPerMinute)) { ValueChanged = value => _averagePagesPerMinute = (int)value });
        properties.Add(new PrintInt32Property(nameof(NumberOfJobs)) { ValueChanged = value => _numberOfJobs = (int)value });
        properties.Add(new PrintQueueAttributeProperty(nameof(QueueAttributes)) { ValueChanged = value => _attributes = (PrintQueueAttributes)value });
        properties.Add(new PrintDriverProperty(nameof(QueueDriver)) { ValueChanged = value => _queueDriver = (PrintDriver)value });
        properties.Add(new PrintPortProperty(nameof(QueuePort)) { ValueChanged = value => _queuePort = (PrintPort)value });
        properties.Add(new PrintProcessorProperty(nameof(QueuePrintProcessor)) { ValueChanged = value => _queuePrintProcessor = (PrintProcessor)value });
        properties.Add(new PrintServerProperty(nameof(HostingPrintServer)) { ValueChanged = value => _hostingPrintServer = (PrintServer)value });
        properties.Add(new PrintQueueStatusProperty(nameof(QueueStatus)) { ValueChanged = value => _status = (PrintQueueStatus)value });
        properties.Add(new PrintStringProperty(nameof(SeparatorFile)) { ValueChanged = value => _separatorFile = (string)value });
        properties.Add(new PrintTicketProperty(nameof(DefaultPrintTicket)) { ValueChanged = value => _defaultPrintTicket = (PrintTicket)value });
        properties.Add(new PrintTicketProperty(nameof(UserPrintTicket)) { ValueChanged = value => _userPrintTicket = (PrintTicket)value });
        properties.Add(new PrintBooleanProperty(IsXpsEnabled) { ValueChanged = value => _isXpsDevice = (bool)value });
    }

    /// <summary>Reads a property when the print system has not supplied it yet, and has <see cref="Refresh"/> read it from then on.</summary>
    /// <param name="name">The name of the property.</param>
    /// <exception cref="InvalidOperationException">Another thread owns the queue.</exception>
    /// <exception cref="PrintSystemException">The property cannot be read.</exception>
    private void Fetch(string name)
    {
        VerifyAccess();
        if (PrintServer.IsKnown(PropertiesCollection.GetProperty(name)))
        {
            return;
        }

        try
        {
            LoadValue(name);
        }
        catch (Win32Exception failure)
        {
            throw new PrintSystemException(
                PrinterHResult.HResultFromWin32(failure.NativeErrorCode),
                "PrintSystemException.PrintQueue.GetUninitializedProperty",
                failure);
        }

        if (_refreshFilter.Contains(name))
        {
            return;
        }

        _refreshFilter.Add(name);
    }

    /// <summary>Reads the properties of the refresh filter from the print system.</summary>
    /// <param name="force">True to read the properties the print system already supplied.</param>
    /// <exception cref="Win32Exception">The print system refused.</exception>
    private void Populate(bool force)
    {
        if (force)
        {
            Queue.Refresh();
        }

        foreach (var name in _refreshFilter)
        {
            if (force || PropertiesCollection.GetProperty(name)?.IsInitialized == false)
            {
                LoadValue(name);
            }
        }
    }

    /// <summary>Reads one property from the print system.</summary>
    /// <param name="name">The name of the property.</param>
    /// <exception cref="Win32Exception">The print system refused.</exception>
    private void LoadValue(string name)
    {
        if (Array.IndexOf(PrimaryNames, name) < 0 || string.Equals(name, IsXpsEnabled, StringComparison.Ordinal))
        {
            return;
        }

        if (string.Equals(name, nameof(HostingPrintServer), StringComparison.Ordinal))
        {
            LoadObject(name, _hostingPrintServer);
            return;
        }

        var value = Queue.GetValue(name);
        object wrapped = (name, value) switch
        {
            (nameof(QueueDriver), string text) => new PrintDriver(text),
            (nameof(QueuePort), string text) => new PrintPort(text),
            (nameof(QueuePrintProcessor), string text) => new PrintProcessor(text),
            _ => value,
        };
        LoadObject(name, wrapped);
        if (string.Equals(name, nameof(DefaultPrintTicket), StringComparison.Ordinal))
        {
            _defaultTicketSnapshot = Snapshot(_defaultPrintTicket);
        }

        if (!string.Equals(name, nameof(UserPrintTicket), StringComparison.Ordinal))
        {
            return;
        }

        _userTicketSnapshot = Snapshot(_userPrintTicket);
    }

    /// <summary>Stores a value the print system supplies in a property; a property that takes no null is only marked as supplied.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="value">The value.</param>
    private void LoadObject(string name, object value)
    {
        var property = PropertiesCollection.GetProperty(name);
        if (value is null && property is not PrintStringProperty)
        {
            property.MarkSupplied();
            return;
        }

        property.Load(value);
    }

    /// <summary>Assigns the share name for the caller and sets or clears the shared attribute with it.</summary>
    /// <param name="property">The share name property.</param>
    /// <param name="value">The new share name; null to stop sharing the queue.</param>
    private void AssignShareName(PrintProperty property, string value)
    {
        // The comparison needs the current share name, and the attributes are changed with it.
        Fetch(nameof(ShareName));
        Fetch(nameof(QueueAttributes));
        if (string.Equals(_shareName, value, StringComparison.Ordinal))
        {
            return;
        }

        _shareName = value;
        property.Value = value;
        var attributes = PropertiesCollection.GetProperty(nameof(QueueAttributes));
        attributes.Load(value is null ? _attributes & ~PrintQueueAttributes.Shared : _attributes | PrintQueueAttributes.Shared);
        attributes.IsDirty = true;
    }

    /// <summary>Assigns a text property and marks it changed.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="field">The field that holds the value.</param>
    /// <param name="value">The new value.</param>
    private void StoreText(string name, ref string field, string value)
    {
        Fetch(name);
        if (string.Equals(field, value, StringComparison.Ordinal))
        {
            return;
        }

        field = value;
        PropertiesCollection.GetProperty(name).Value = value;
    }

    /// <summary>Assigns a number property and marks it changed.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="field">The field that holds the value.</param>
    /// <param name="value">The new value.</param>
    private void StoreNumber(string name, ref int field, int value)
    {
        Fetch(name);
        if (field == value)
        {
            return;
        }

        field = value;
        PropertiesCollection.GetProperty(name).Value = value;
    }

    /// <summary>Assigns a driver, a port or a print processor and marks the property changed.</summary>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <param name="name">The name of the property.</param>
    /// <param name="field">The field that holds the value.</param>
    /// <param name="value">The new value.</param>
    private void StoreObject<T>(string name, ref T field, T value)
        where T : PrintSystemObject
    {
        VerifyAccess();
        if (ReferenceEquals(field, value))
        {
            return;
        }

        field = value;
        PropertiesCollection.GetProperty(name).Value = value;
    }

    /// <summary>Assigns a print ticket and marks the property changed.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="field">The field that holds the ticket.</param>
    /// <param name="snapshot">The field that holds the markup of the ticket.</param>
    /// <param name="value">The new ticket.</param>
    private void StoreTicket(string name, ref PrintTicket field, ref byte[] snapshot, PrintTicket value)
    {
        VerifyAccess();
        if (ReferenceEquals(field, value))
        {
            return;
        }

        field = value;
        snapshot = Snapshot(value);
        PropertiesCollection.GetProperty(name).Value = value;
    }

    /// <summary>Marks a print ticket property changed when the ticket was changed in place since it was read or assigned.</summary>
    /// <param name="name">The name of the property.</param>
    /// <param name="ticket">The ticket.</param>
    /// <param name="snapshot">The field that holds the markup of the ticket.</param>
    private void MarkChangedTicket(string name, PrintTicket ticket, ref byte[] snapshot)
    {
        var property = PropertiesCollection.GetProperty(name);
        if (ticket is null || property.IsDirty)
        {
            return;
        }

        var current = Snapshot(ticket);
        if (snapshot is not null && current.AsSpan().SequenceEqual(snapshot))
        {
            return;
        }

        snapshot = current;
        property.IsDirty = true;
    }

    /// <summary>Pauses, resumes or purges the queue.</summary>
    /// <param name="command">What to do.</param>
    /// <param name="resourceKey">The resource key of the message of a refusal.</param>
    /// <exception cref="PrintQueueException">The print system refused.</exception>
    private void Control(PrintQueueCommand command, string resourceKey)
    {
        VerifyAccess();
        try
        {
            Queue.Control(command);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, resourceKey);
        }
    }

    /// <summary>Creates the exception for an operation the print system refused.</summary>
    /// <param name="failure">The failure the print system reported.</param>
    /// <param name="resourceKey">The resource key of the message.</param>
    /// <returns>The exception to throw.</returns>
    private PrintQueueException CreateException(Win32Exception failure, string resourceKey) =>
        new(PrinterHResult.HResultFromWin32(failure.NativeErrorCode), resourceKey, Name, failure);
}
