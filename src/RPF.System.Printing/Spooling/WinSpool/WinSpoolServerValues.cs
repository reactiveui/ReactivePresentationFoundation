// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Printing.Spooling.WinSpool;

/// <summary>Translates the settings of a print server between the print system and the named values of the Windows spooler.</summary>
internal static class WinSpoolServerValues
{
    /// <summary>The thread priority Windows counts as normal, which .NET counts as two.</summary>
    private const int NormalPriorityOffset = (int)ThreadPriority.Normal;

    /// <summary>The names the spooler keeps the settings under, and the kind of each setting, by the name of the print system.</summary>
    private static readonly Dictionary<string, (string Name, ValueKind Kind)> Settings = new(StringComparer.Ordinal)
    {
        [nameof(PrintServer.DefaultSpoolDirectory)] = ("DefaultSpoolDirectory", ValueKind.Text),
        [nameof(PrintServer.PortThreadPriority)] = ("PortThreadPriority", ValueKind.Priority),
        [nameof(PrintServer.DefaultPortThreadPriority)] = ("PortThreadPriorityDefault", ValueKind.Priority),
        [nameof(PrintServer.SchedulerPriority)] = ("SchedulerThreadPriority", ValueKind.Priority),
        [nameof(PrintServer.DefaultSchedulerPriority)] = ("SchedulerThreadPriorityDefault", ValueKind.Priority),
        [nameof(PrintServer.BeepEnabled)] = ("BeepEnabled", ValueKind.Flag),
        [nameof(PrintServer.NetPopup)] = ("NetPopup", ValueKind.Flag),
        [nameof(PrintServer.EventLog)] = ("EventLog", ValueKind.EventLog),
        [nameof(PrintServer.MajorVersion)] = ("MajorVersion", ValueKind.Number),
        [nameof(PrintServer.MinorVersion)] = ("MinorVersion", ValueKind.Number),
        [nameof(PrintServer.RestartJobOnPoolTimeout)] = ("RestartJobOnPoolError", ValueKind.Number),
        [nameof(PrintServer.RestartJobOnPoolEnabled)] = ("RestartJobOnPoolEnabled", ValueKind.Flag),
    };

    /// <summary>The kinds of settings.</summary>
    private enum ValueKind
    {
        /// <summary>A string.</summary>
        Text,

        /// <summary>A number.</summary>
        Number,

        /// <summary>A number that is zero for off.</summary>
        Flag,

        /// <summary>A thread priority, which Windows counts from minus two to two.</summary>
        Priority,

        /// <summary>The kinds of events the server logs.</summary>
        EventLog,
    }

    /// <summary>Reads a setting of a print server.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="handle">The handle of the server.</param>
    /// <param name="name">The name of the setting in the print system.</param>
    /// <returns>The value; null when the print system has no such setting or the spooler has no value for it.</returns>
    internal static object? Read(IWinSpoolApi api, SafeHandle handle, string name)
    {
        if (!Settings.TryGetValue(name, out var setting) || api.GetPrinterData(handle, setting.Name) is not { } stored)
        {
            return null;
        }

        if (setting.Kind == ValueKind.Text)
        {
            return stored as string;
        }

        return stored is int number ? FromNumber(number, setting.Kind) : null;
    }

    /// <summary>Writes a setting of a print server.</summary>
    /// <param name="api">The spooler functions.</param>
    /// <param name="handle">The handle of the server.</param>
    /// <param name="name">The name of the setting in the print system.</param>
    /// <param name="value">The value.</param>
    /// <returns>Whether the spooler has such a setting and the value is of its kind.</returns>
    internal static bool Write(IWinSpoolApi api, SafeHandle handle, string name, object? value)
    {
        if (!Settings.TryGetValue(name, out var setting) || ToStored(value) is not { } stored)
        {
            return false;
        }

        api.SetPrinterData(handle, setting.Name, stored);
        return true;
    }

    /// <summary>Turns a stored number into the value of its kind.</summary>
    /// <param name="number">The stored number.</param>
    /// <param name="kind">The kind of the setting.</param>
    /// <returns>The value.</returns>
    private static object FromNumber(int number, ValueKind kind) => kind switch
    {
        ValueKind.Flag => number != 0,
        ValueKind.Priority => (ThreadPriority)(Math.Clamp(number, -NormalPriorityOffset, NormalPriorityOffset) + NormalPriorityOffset),
        ValueKind.EventLog => (PrintServerEventLoggingTypes)number,
        _ => number,
    };

    /// <summary>Turns a value into the string or the number the spooler stores.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The stored value; null for a value of no known kind.</returns>
    private static object? ToStored(object? value) => value switch
    {
        string text => text,
        int number => number,
        bool flag => flag ? 1 : 0,
        ThreadPriority priority => (int)priority - NormalPriorityOffset,
        PrintServerEventLoggingTypes events => (int)events,
        _ => null,
    };
}
