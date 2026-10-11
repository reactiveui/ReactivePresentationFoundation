// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
// Adapted from dotnet/wpf BindingDiagnostics.cs.
namespace System.Windows.Diagnostics;

/// <summary>Provides a notification infrastructure for listening to binding failure events.</summary>
public static class BindingDiagnostics
{
    /// <summary>The environment variable a diagnostics tool sets to request XAML source information.</summary>
    private const string EnableVariable = "ENABLE_XAML_DIAGNOSTICS_SOURCE_INFO";

    /// <summary>The most failures cached before the first listener attaches.</summary>
    private const int MaxPendingEvents = 2000;

    /// <summary>Guards the listeners and the pending list.</summary>
    private static readonly Lock Gate = new();

    /// <summary>The failures raised before the first listener attached, or null once flushed.</summary>
    private static List<BindingFailedEventArgs>? _pending;

    /// <summary>The attached listeners.</summary>
    private static EventHandler<BindingFailedEventArgs>? _bindingFailed;

    /// <summary>Initializes static members of the <see cref="BindingDiagnostics"/> class: failures are cached for the first listener only while diagnostics are on.</summary>
    static BindingDiagnostics() => _pending = IsEnabled ? [] : null;

    /// <summary>Occurs when a binding fails and a diagnostics tool is attached; handlers should return quickly and not cache the arguments.</summary>
    public static event EventHandler<BindingFailedEventArgs> BindingFailed
    {
        add
        {
            if (!IsEnabled)
            {
                return;
            }

            List<BindingFailedEventArgs>? flushed;
            lock (Gate)
            {
                _bindingFailed += value;
                flushed = _pending;
                _pending = null;
            }

            if (flushed is null)
            {
                return;
            }

            foreach (var args in flushed)
            {
                value(null, args);
            }
        }

        remove
        {
            lock (Gate)
            {
                _bindingFailed -= value;
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether a debugger is attached and diagnostics were requested; tests set it.</summary>
    internal static bool IsEnabled { get; set; } = System.Diagnostics.Debugger.IsAttached && !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(EnableVariable));

    /// <summary>Raises the failure to listeners, or caches it until the first listener attaches.</summary>
    /// <param name="args">The failure.</param>
    internal static void NotifyBindingFailed(BindingFailedEventArgs args)
    {
        if (!IsEnabled)
        {
            return;
        }

        EventHandler<BindingFailedEventArgs>? handlers;
        lock (Gate)
        {
            if (_pending is not null)
            {
                if (_pending.Count < MaxPendingEvents)
                {
                    _pending.Add(args);
                }

                return;
            }

            handlers = _bindingFailed;
        }

        handlers?.Invoke(null, args);
    }
}
