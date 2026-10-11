// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Printing/CPP/src/LocalPrintServer.cpp.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Printing.IndexedProperties;
using System.Printing.Spooling;

namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print server of this machine, with its default print queue and its connections to shared print queues.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public sealed class LocalPrintServer : PrintServer
{
    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public LocalPrintServer() => AddLocalProperties();

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class and reads the named settings.</summary>
    /// <param name="propertiesFilter">The settings to read at once and on every refresh.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public LocalPrintServer(LocalPrintServerIndexedProperty[] propertiesFilter)
        : base(null, ConvertPropertyFilterToString(propertiesFilter)) =>
        AddLocalProperties();

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class and reads the named settings.</summary>
    /// <param name="propertiesFilter">The settings to read at once and on every refresh.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public LocalPrintServer(LocalPrintServerIndexedProperty[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
        : base(null, ConvertPropertyFilterToString(propertiesFilter), desiredAccess) =>
        AddLocalProperties();

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class.</summary>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public LocalPrintServer(PrintSystemDesiredAccess desiredAccess)
        : base(desiredAccess) =>
        AddLocalProperties();

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class and reads the named settings.</summary>
    /// <param name="propertiesFilter">The names of the settings to read at once and on every refresh.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public LocalPrintServer(string[] propertiesFilter)
        : base(null, propertiesFilter) =>
        AddLocalProperties();

    /// <summary>Initializes a new instance of the <see cref="LocalPrintServer"/> class and reads the named settings.</summary>
    /// <param name="propertiesFilter">The names of the settings to read at once and on every refresh.</param>
    /// <param name="desiredAccess">The access to open the server with.</param>
    /// <exception cref="PrintServerException">The print server cannot be reached.</exception>
    public LocalPrintServer(string[] propertiesFilter, PrintSystemDesiredAccess desiredAccess)
        : base(null, propertiesFilter, desiredAccess) =>
        AddLocalProperties();

    /// <summary>Gets or sets the default print queue. A new default takes effect on <see cref="Commit"/>.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">No default print queue is set, or it cannot be read.</exception>
    public PrintQueue DefaultPrintQueue
    {
        get
        {
            Fetch(nameof(DefaultPrintQueue));
            return field;
        }

        set
        {
            VerifyAccess();
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            PropertiesCollection.GetProperty(nameof(DefaultPrintQueue)).Value = value;
        }
    }

    /// <summary>Gets the default print queue of this machine.</summary>
    /// <returns>The default print queue.</returns>
    /// <exception cref="PrintServerException">No default print queue is set, or the print server cannot be reached.</exception>
    public static PrintQueue GetDefaultPrintQueue() => new LocalPrintServer().DefaultPrintQueue;

    /// <summary>Makes a changed default print queue the default of this machine and writes the changed settings.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The default print queue cannot be set.</exception>
    /// <exception cref="PrintCommitAttributesException">A setting was refused.</exception>
    public override void Commit()
    {
        VerifyAccess();
        var property = PropertiesCollection.GetProperty(nameof(DefaultPrintQueue));
        if (property.IsDirty)
        {
            try
            {
                Spooler.DefaultQueueName = ((PrintQueue)property.Value).FullName;
            }
            catch (Win32Exception failure)
            {
                throw CreateException(failure, "PrintSystemException.PrintServer.SetDefaultPrinter");
            }

            property.MarkSupplied();
        }

        base.Commit();
    }

    /// <summary>Connects this machine to a shared print queue.</summary>
    /// <param name="printer">The queue on another print server.</param>
    /// <returns>True when the connection exists afterwards.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The connection cannot be made.</exception>
    public bool ConnectToPrintQueue(PrintQueue printer) => ConnectToPrintQueue(GetPath(printer));

    /// <summary>Connects this machine to a shared print queue.</summary>
    /// <param name="printQueuePath">The path of the queue, in the form \\server\queue.</param>
    /// <returns>True when the connection exists afterwards.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The connection cannot be made.</exception>
    public bool ConnectToPrintQueue(string printQueuePath)
    {
        VerifyAccess();
        try
        {
            return Spooler.Connect(printQueuePath);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, "PrintSystemException.PrintServer.AddConnection");
        }
    }

    /// <summary>Removes the connection of this machine to a shared print queue.</summary>
    /// <param name="printer">The queue on another print server.</param>
    /// <returns>True when a connection was removed.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The connection cannot be removed.</exception>
    public bool DisconnectFromPrintQueue(PrintQueue printer) => DisconnectFromPrintQueue(GetPath(printer));

    /// <summary>Removes the connection of this machine to a shared print queue.</summary>
    /// <param name="printQueuePath">The path of the queue, in the form \\server\queue.</param>
    /// <returns>True when a connection was removed.</returns>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">The connection cannot be removed.</exception>
    public bool DisconnectFromPrintQueue(string printQueuePath)
    {
        VerifyAccess();
        try
        {
            return Spooler.Disconnect(printQueuePath);
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, "PrintSystemException.PrintServer.DeleteConnection");
        }
    }

    /// <summary>Reads the default print queue and the settings of the server from the print system again.</summary>
    /// <exception cref="InvalidOperationException">Another thread owns the server.</exception>
    /// <exception cref="PrintServerException">No default print queue is set, or a setting cannot be read.</exception>
    public override void Refresh()
    {
        VerifyAccess();
        Load(nameof(DefaultPrintQueue), true);
        base.Refresh();
    }

    /// <inheritdoc/>
    private protected override void Load(string name, bool force)
    {
        if (!string.Equals(name, nameof(DefaultPrintQueue), StringComparison.Ordinal))
        {
            base.Load(name, force);
            return;
        }

        var property = PropertiesCollection.GetProperty(name);
        if (!force && IsKnown(property))
        {
            return;
        }

        try
        {
            var fullName = Spooler.DefaultQueueName;
            var isConnection = PrintQueuePath.TrySplit(fullName, out var serverName, out var queueName);
            property.Load(isConnection ? new PrintQueue(new PrintServer(Spooler, serverName), queueName) : new PrintQueue(this, fullName));
        }
        catch (Win32Exception failure)
        {
            throw CreateException(failure, "PrintSystemException.PrintServer.GetDefaultPrinter");
        }
    }

    /// <summary>Builds the path of a queue on its print server.</summary>
    /// <param name="printer">The queue.</param>
    /// <returns>The path, in the form \\server\queue.</returns>
    private static string GetPath(PrintQueue printer)
    {
        ArgumentNullException.ThrowIfNull(printer);
        return printer.HostingPrintServer.Name + '\\' + printer.Name;
    }

    /// <summary>Adds the default print queue property, linked to <see cref="DefaultPrintQueue"/>.</summary>
    private void AddLocalProperties() =>
        AddProperty(new PrintQueueProperty(nameof(DefaultPrintQueue)) { ValueChanged = value => DefaultPrintQueue = (PrintQueue)value });
}
