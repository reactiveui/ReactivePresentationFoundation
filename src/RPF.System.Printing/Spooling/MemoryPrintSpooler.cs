// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Printing.Spooling.Schema;

namespace System.Printing.Spooling;

/// <summary>A print system inside this process. It keeps print queues and their settings in memory and needs no operating system spooler.</summary>
internal sealed class MemoryPrintSpooler : IPrintSpooler
{
    /// <summary>The major version a Windows spooler reports.</summary>
    private const int SpoolerMajorVersion = 3;

    /// <summary>The number of seconds after which a job of a printer pool restarts on another port.</summary>
    private const int DefaultRestartTimeout = 600;

    /// <summary>Guards the queues, the connections and the settings.</summary>
    private readonly Lock _gate = new();

    /// <summary>The print queues of the local server, by name.</summary>
    private readonly Dictionary<string, MemoryPrintQueueState> _queues = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>The paths of the connected shared queues.</summary>
    private readonly List<string> _connections = [];

    /// <summary>The settings of the local server, by name.</summary>
    private readonly Dictionary<string, object?> _serverValues = CreateServerValues();

    /// <summary>Stores the name of the default print queue.</summary>
    private string? _defaultQueue;

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintSpooler"/> class for this machine.</summary>
    internal MemoryPrintSpooler()
        : this(Environment.MachineName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MemoryPrintSpooler"/> class.</summary>
    /// <param name="machineName">The name of the machine the local server is named after.</param>
    /// <param name="clock">The clock that stamps print jobs; null for the system clock.</param>
    /// <param name="device">What the printers of the queues can do; null for a generic printer whose default media size follows the region of the user.</param>
    internal MemoryPrintSpooler(string machineName, TimeProvider? clock = null, PrintDeviceDescription? device = null)
    {
        LocalServerName = PrintQueuePath.Prefix + machineName;
        Clock = clock ?? TimeProvider.System;
        Device = device ?? PrintDeviceDescription.CreateGeneric(RegionInfo.CurrentRegion.IsMetric);
    }

    /// <inheritdoc/>
    public string LocalServerName { get; }

    /// <inheritdoc/>
    public string DefaultQueueName
    {
        get
        {
            lock (_gate)
            {
                return _defaultQueue ?? throw new Win32Exception(PrintSpoolerError.FileNotFound);
            }
        }

        set
        {
            lock (_gate)
            {
                if (value is null || (!_queues.ContainsKey(value) && !IsConnected(value)))
                {
                    throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
                }

                _defaultQueue = value;
            }
        }
    }

    /// <summary>Gets the clock that stamps print jobs.</summary>
    internal TimeProvider Clock { get; }

    /// <summary>Gets what the printers of the queues can do.</summary>
    internal PrintDeviceDescription Device { get; }

    /// <inheritdoc/>
    public IPrintSpoolerServer OpenServer(string? name, PrintSystemDesiredAccess access)
    {
        if (!IsLocalServer(name))
        {
            throw new Win32Exception(PrintSpoolerError.ServerUnavailable);
        }

        return new MemoryPrintServer(this, access);
    }

    /// <inheritdoc/>
    public bool Connect(string path)
    {
        lock (_gate)
        {
            if (!PrintQueuePath.TrySplit(path, out var server, out var queue) || !IsLocalServer(server) || !_queues.ContainsKey(queue))
            {
                throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
            }

            if (!IsConnected(path))
            {
                _connections.Add(path);
            }

            return true;
        }
    }

    /// <inheritdoc/>
    public bool Disconnect(string path)
    {
        lock (_gate)
        {
            var index = _connections.FindIndex(connection => string.Equals(connection, path, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
            }

            _connections.RemoveAt(index);
            if (string.Equals(_defaultQueue, path, StringComparison.OrdinalIgnoreCase))
            {
                _defaultQueue = null;
            }

            return true;
        }
    }

    /// <summary>Reads a setting of the local server.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The value; null for a name the server does not have.</returns>
    internal object? GetServerValue(string name)
    {
        lock (_gate)
        {
            return _serverValues.GetValueOrDefault(name);
        }
    }

    /// <summary>Changes a setting of the local server.</summary>
    /// <param name="name">The name of the setting.</param>
    /// <param name="value">The new value.</param>
    internal void SetServerValue(string name, object? value)
    {
        lock (_gate)
        {
            if (!_serverValues.ContainsKey(name))
            {
                throw new Win32Exception(PrintSpoolerError.InvalidParameter);
            }

            _serverValues[name] = value;
        }
    }

    /// <summary>Lists the local queues, the connections, or both.</summary>
    /// <param name="local">True to list the queues of the local server.</param>
    /// <param name="connections">True to list the paths of the connected queues.</param>
    /// <returns>The names.</returns>
    internal List<string> GetQueueNames(bool local, bool connections)
    {
        lock (_gate)
        {
            List<string> names = [];
            if (local)
            {
                foreach (var queue in _queues.Values)
                {
                    names.Add(queue.Name);
                }
            }

            if (connections)
            {
                names.AddRange(_connections);
            }

            return names;
        }
    }

    /// <summary>Finds a queue by its name or by the path of a connection to it.</summary>
    /// <param name="name">The name or the path.</param>
    /// <returns>The queue.</returns>
    /// <exception cref="Win32Exception">No queue has this name.</exception>
    internal MemoryPrintQueueState FindQueue(string? name)
    {
        lock (_gate)
        {
            var queueName = PrintQueuePath.TrySplit(name, out var server, out var queue) && IsLocalServer(server) ? queue : name;
            return queueName is not null && _queues.TryGetValue(queueName, out var state)
                ? state
                : throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
        }
    }

    /// <summary>Adds a queue to the local server.</summary>
    /// <param name="name">The name of the queue.</param>
    /// <param name="values">The settings of the queue.</param>
    internal void AddQueue(string name, IReadOnlyDictionary<string, object?> values)
    {
        lock (_gate)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
            }

            if (_queues.ContainsKey(name))
            {
                throw new Win32Exception(PrintSpoolerError.PrinterAlreadyExists);
            }

            _queues.Add(name, new(this, name, values));
        }
    }

    /// <summary>Gives a queue another name.</summary>
    /// <param name="queue">The queue.</param>
    /// <param name="name">The new name.</param>
    internal void RenameQueue(MemoryPrintQueueState queue, string? name)
    {
        lock (_gate)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new Win32Exception(PrintSpoolerError.InvalidPrinterName);
            }

            if (string.Equals(queue.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                queue.Name = name;
                return;
            }

            if (_queues.ContainsKey(name))
            {
                throw new Win32Exception(PrintSpoolerError.PrinterAlreadyExists);
            }

            _ = _queues.Remove(queue.Name);
            if (string.Equals(_defaultQueue, queue.Name, StringComparison.OrdinalIgnoreCase))
            {
                _defaultQueue = name;
            }

            queue.Name = name;
            _queues.Add(name, queue);
        }
    }

    /// <summary>Removes a queue from the local server, with the connections to it.</summary>
    /// <param name="queue">The queue.</param>
    /// <returns>True when the queue was removed.</returns>
    internal bool RemoveQueue(MemoryPrintQueueState queue)
    {
        lock (_gate)
        {
            if (!_queues.Remove(queue.Name))
            {
                return false;
            }

            var path = LocalServerName + '\\' + queue.Name;
            _ = _connections.RemoveAll(connection => string.Equals(connection, path, StringComparison.OrdinalIgnoreCase));
            if (string.Equals(_defaultQueue, queue.Name, StringComparison.OrdinalIgnoreCase) || string.Equals(_defaultQueue, path, StringComparison.OrdinalIgnoreCase))
            {
                _defaultQueue = null;
            }

            queue.IsDeleted = true;
            return true;
        }
    }

    /// <summary>Runs an action while no other thread reads or changes the spooler.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="state">The state the action works on.</param>
    /// <param name="action">The action.</param>
    /// <returns>The result of the action.</returns>
    internal TResult Locked<TState, TResult>(TState state, Func<TState, TResult> action)
    {
        lock (_gate)
        {
            return action(state);
        }
    }

    /// <summary>Creates the settings a print server starts with.</summary>
    /// <returns>The settings, by name.</returns>
    private static Dictionary<string, object?> CreateServerValues()
    {
        Dictionary<string, object?> values = [with(StringComparer.Ordinal)];
        values[nameof(PrintServer.DefaultSpoolDirectory)] = IO.Path.Combine(IO.Path.GetTempPath(), "spool");
        values[nameof(PrintServer.PortThreadPriority)] = ThreadPriority.Normal;
        values[nameof(PrintServer.DefaultPortThreadPriority)] = ThreadPriority.Normal;
        values[nameof(PrintServer.SchedulerPriority)] = ThreadPriority.Normal;
        values[nameof(PrintServer.DefaultSchedulerPriority)] = ThreadPriority.Normal;
        values[nameof(PrintServer.BeepEnabled)] = false;
        values[nameof(PrintServer.NetPopup)] = false;
        values[nameof(PrintServer.EventLog)] = PrintServerEventLoggingTypes.LogPrintingWarningEvents;
        values[nameof(PrintServer.MajorVersion)] = SpoolerMajorVersion;
        values[nameof(PrintServer.MinorVersion)] = 0;
        values[nameof(PrintServer.RestartJobOnPoolTimeout)] = DefaultRestartTimeout;
        values[nameof(PrintServer.RestartJobOnPoolEnabled)] = true;
        return values;
    }

    /// <summary>Tells whether a server name means the server of this machine.</summary>
    /// <param name="name">The name; null or empty for the local server.</param>
    /// <returns>True for the local server.</returns>
    private bool IsLocalServer(string? name) =>
        string.IsNullOrEmpty(name)
        || string.Equals(name, LocalServerName, StringComparison.OrdinalIgnoreCase)
        || string.Equals(name, LocalServerName[PrintQueuePath.Prefix.Length..], StringComparison.OrdinalIgnoreCase);

    /// <summary>Tells whether a connection to a path exists. The caller holds the lock.</summary>
    /// <param name="path">The path of the shared queue.</param>
    /// <returns>True when the path is connected.</returns>
    private bool IsConnected(string path) => _connections.Exists(connection => string.Equals(connection, path, StringComparison.OrdinalIgnoreCase));
}
