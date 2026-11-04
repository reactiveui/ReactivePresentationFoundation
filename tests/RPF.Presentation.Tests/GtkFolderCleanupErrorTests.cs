// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks reporting of background watcher cleanup failures.</summary>
[NotInParallel]
public sealed class GtkFolderCleanupErrorTests
{
    /// <summary>The marker used to identify the test failure.</summary>
    private const string TraceMarker = "cleanup trace marker";

    /// <summary>A failure is traced when it is captured before or after the tree closes.</summary>
    /// <param name="closeFirst">Whether the owner has closed before the failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClosedTreeTracesCleanupFailure(bool closeFirst)
    {
        var (capture, close) = CreateReceiver();
        using var listener = new RecordingListener();
        _ = Trace.Listeners.Add(listener);
        try
        {
            var failure = new InvalidOperationException(TraceMarker);
            if (closeFirst)
            {
                close();
            }

            capture(failure);
            if (!closeFirst)
            {
                close();
            }

            await Assert.That(listener.Text.Contains(TraceMarker, StringComparison.Ordinal)).IsTrue();
            await Assert.That(listener.Text.Split(TraceMarker).Length - 1).IsEqualTo(1);
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    /// <summary>A failure racing closure is traced once even when both paths observe it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcurrentClosureTracesFailureOnce()
    {
        var (capture, close) = CreateReceiver();
        using var listener = new RecordingListener();
        _ = Trace.Listeners.Add(listener);
        try
        {
            const string Marker = "concurrent cleanup marker";
            var failure = new InvalidOperationException(Marker);
            await Task.WhenAll(Task.Run(close), Task.Run(() => capture(failure)));
            await Assert.That(listener.Text.Split(Marker).Length - 1).IsEqualTo(1);
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }
    }

    /// <summary>Creates the tree's cleanup failure receiver.</summary>
    /// <returns>The capture and close operations.</returns>
    private static (Action<Exception> Capture, Action Close) CreateReceiver()
    {
        var type = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkFolderRootTree", throwOnError: true)!
            .GetNestedType("CleanupErrors", BindingFlags.NonPublic)!;
        var errors = Activator.CreateInstance(type, nonPublic: true)!;
        var capture = type.GetMethod("Capture", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action<Exception>>(errors);
        var close = type.GetMethod("Close", BindingFlags.Instance | BindingFlags.NonPublic)!.CreateDelegate<Action>(errors);
        return (capture, close);
    }

    /// <summary>Collects trace output for a bounded assertion.</summary>
    private sealed class RecordingListener : TraceListener
    {
        /// <summary>The collected trace output.</summary>
        private readonly StringBuilder _text = new();

        /// <summary>Gets the collected text.</summary>
        internal string Text => _text.ToString();

        /// <inheritdoc />
        public override void Write(string? message) => _ = _text.Append(message);

        /// <inheritdoc />
        public override void WriteLine(string? message) => _ = _text.AppendLine(message);
    }
}
