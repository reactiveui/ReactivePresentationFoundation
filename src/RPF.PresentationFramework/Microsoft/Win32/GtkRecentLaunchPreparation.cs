// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.Security;

namespace Microsoft.Win32;

/// <summary>Prepares and caches a process launch prefix without waiting on the GTK thread.</summary>
internal sealed class GtkRecentLaunchPreparation
{
    /// <summary>Protects starting and publishing the work.</summary>
    private readonly Lock _gate = new();

    /// <summary>The potentially blocking identity reader.</summary>
    private readonly Func<string[]?> _read;

    /// <summary>Schedules the single reader on a background thread.</summary>
    private readonly Action<Action> _schedule;

    /// <summary>The completed prefix, when identity could be established.</summary>
    private string[]? _prefix;

    /// <summary>Whether an identity reader is pending or running.</summary>
    private bool _running;

    /// <summary>Identifies each distinct reader attempt for bounded retry waits.</summary>
    private long _attempt;

    /// <summary>Initializes a new instance of the <see cref="GtkRecentLaunchPreparation"/> class.</summary>
    /// <param name="read">The potentially blocking identity reader.</param>
    /// <param name="schedule">An optional scheduler for deterministic tests.</param>
    internal GtkRecentLaunchPreparation(Func<string[]?> read, Action<Action>? schedule = null)
    {
        _read = read;
        _schedule = schedule ?? Schedule;
    }

    /// <summary>Reads the current Linux process identity on a worker thread.</summary>
    /// <returns>The replayable prefix, or null when it cannot be established.</returns>
    internal static string[]? ReadCurrent()
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        using var stream = File.OpenRead("/proc/self/cmdline");
        var bytes = new byte[GtkApplicationLaunchPrefix.MaximumCommandLineBytes + 1];
        var count = 0;
        while (count < bytes.Length)
        {
            var read = stream.Read(bytes, count, bytes.Length - count);
            if (read == 0)
            {
                break;
            }

            count += read;
        }

        return GtkApplicationLaunchPrefix.TryCreate(bytes.AsSpan(0, count), Environment.GetCommandLineArgs(), Environment.ProcessPath, out var prefix) ? prefix : null;
    }

    /// <summary>Starts at most one reader when a result is not already cached.</summary>
    internal void Start()
    {
        lock (_gate)
        {
            if (_running || _prefix is not null)
            {
                return;
            }

            _running = true;
            _attempt++;
        }

        try
        {
            _schedule(Read);
        }
        catch (Exception exception) when (exception is OutOfMemoryException or ThreadStateException or SecurityException or PlatformNotSupportedException)
        {
            lock (_gate)
            {
                _running = false;
            }
        }
    }

    /// <summary>Gets a completed launch prefix without waiting for filesystem work.</summary>
    /// <returns>A copy of the prefix, or null when unavailable.</returns>
    internal string[]? TryGet()
        => GetState().Prefix;

    /// <summary>Reads identity and worker state together so completion cannot look like failure.</summary>
    /// <returns>A copied prefix, pending state and reader attempt identifier.</returns>
    internal (string[]? Prefix, bool IsPending, long Attempt) GetState()
    {
        lock (_gate)
        {
            return (_prefix is null ? null : (string[])_prefix.Clone(), _running, _attempt);
        }
    }

    /// <summary>Starts one background reader independent of the shared thread pool.</summary>
    /// <param name="work">The reader to execute.</param>
    private static void Schedule(Action work) => new Thread(() => work()) { IsBackground = true, Name = "RPF GTK recent launch identity" }.Start();

    /// <summary>Runs and publishes the result without involving the GTK thread.</summary>
    private void Read()
    {
        string[]? prefix;
        try
        {
            prefix = _read();
        }
        catch (Exception)
        {
            // A failed background identity read must not terminate the application.
            lock (_gate)
            {
                _running = false;
            }

            return;
        }

        lock (_gate)
        {
            _prefix = prefix is null ? null : (string[])prefix.Clone();
            _running = false;
        }
    }
}
