// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace RPF.Presentation;

/// <summary>
/// Reports the end of the session of a desktop that tells its processes by a signal: the login manager of Linux and the other Unix desktops
/// sends SIGHUP to the processes of a session that is logged off and SIGTERM to those that are shut down. The signals are taken only while the
/// application has a <see cref="Application.SessionEnding"/> handler.
/// </summary>
internal static class SessionEndSignals
{
    /// <summary>The longest time in milliseconds the application may take to answer, after which the signal is left to end the process.</summary>
    private const int AnswerTimeoutMilliseconds = 10_000;

    /// <summary>Guards the registrations.</summary>
    private static readonly Lock Gate = new();

    /// <summary>Stores the registration for the shutdown signal.</summary>
    private static PosixSignalRegistration? _shutdownRegistration;

    /// <summary>Stores the registration for the logoff signal.</summary>
    private static PosixSignalRegistration? _logoffRegistration;

    /// <summary>Starts or stops listening for the signals.</summary>
    /// <param name="wanted">Whether the application has a handler of the session ending event.</param>
    internal static void Update(bool wanted)
    {
        PresentationRuntime.SessionEndingBackend?.Listen(wanted);

        // Windows tells a window that the session ends; it does not use signals for it.
        if (OperatingSystem.IsWindows() || OperatingSystem.IsBrowser())
        {
            return;
        }

        lock (Gate)
        {
            if (!wanted)
            {
                _shutdownRegistration?.Dispose();
                _logoffRegistration?.Dispose();
                _shutdownRegistration = null;
                _logoffRegistration = null;
                return;
            }

            _shutdownRegistration ??= PosixSignalRegistration.Create(PosixSignal.SIGTERM, static context => Answer(context, ReasonSessionEnding.Shutdown));
            _logoffRegistration ??= PosixSignalRegistration.Create(PosixSignal.SIGHUP, static context => Answer(context, ReasonSessionEnding.Logoff));
        }
    }

    /// <summary>Gives the application the chance to cancel the end of the session.</summary>
    /// <param name="context">The signal. It is canceled, so that it does not end the process, unless the application does not answer in time.</param>
    /// <param name="reason">The reason the session ends.</param>
    private static void Answer(PosixSignalContext context, ReasonSessionEnding reason)
    {
        var application = Application.CurrentOrNull;
        if (application?.IsShutdown != false)
        {
            return;
        }

        // A canceled signal does not end the process: the application shuts down by itself, or has refused to.
        context.Cancel = true;
        try
        {
            _ = application.Dispatcher.Invoke(() => application.HandleSessionEnding(reason), DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromMilliseconds(AnswerTimeoutMilliseconds));
        }
        catch (TimeoutException)
        {
            // An application that does not answer is not allowed to keep the session from ending.
            context.Cancel = false;
        }
        catch (OperationCanceledException)
        {
            context.Cancel = false;
        }
    }
}
