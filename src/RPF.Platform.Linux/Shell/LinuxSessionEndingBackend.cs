// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Threading;
using RPF.Presentation;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>
/// Raises <c>Application.SessionEnding</c> for the announcements of the login manager and the session manager while the application has a
/// handler. The login manager cannot be stopped by a handler that cancels; the session manager can.
/// </summary>
internal sealed class LinuxSessionEndingBackend : ISessionEndingBackend, IDisposable
{
    /// <summary>The longest time in milliseconds that the application may take to answer, after which the end of the session is not held back.</summary>
    private const int AnswerTimeoutMilliseconds = 10_000;

    /// <summary>Creates the watcher that listens while the application has a handler.</summary>
    private readonly Func<LinuxSessionEndWatcher> _create;

    /// <summary>Synchronizes the watcher.</summary>
    private readonly Lock _gate = new();

    /// <summary>The watcher, or null while nobody listens.</summary>
    private LinuxSessionEndWatcher? _watcher;

    /// <summary>Initializes a new instance of the <see cref="LinuxSessionEndingBackend"/> class.</summary>
    /// <param name="create">Creates the watcher that listens while the application has a handler.</param>
    internal LinuxSessionEndingBackend(Func<LinuxSessionEndWatcher> create) => _create = create;

    /// <summary>Gets the watcher that listens now, or null.</summary>
    internal LinuxSessionEndWatcher? Watcher
    {
        get
        {
            lock (_gate)
            {
                return _watcher;
            }
        }
    }

    /// <inheritdoc/>
    public void Listen(bool wanted)
    {
        LinuxSessionEndWatcher? retired = null;
        lock (_gate)
        {
            if (wanted)
            {
                if (_watcher is null)
                {
                    _watcher = _create();
                    _watcher.Start();
                }
            }
            else
            {
                retired = _watcher;
                _watcher = null;
            }
        }

        retired?.Dispose();
    }

    /// <inheritdoc/>
    public void Dispose() => Listen(false);

    /// <summary>Creates the backend that listens on the system and the session bus and asks the application on its dispatcher.</summary>
    /// <param name="applicationId">The identifier that the session manager knows the application by.</param>
    /// <param name="who">The name of the application that the login manager shows.</param>
    /// <returns>The backend.</returns>
    internal static LinuxSessionEndingBackend CreateDefault(string applicationId, string who)
    {
        var startupId = Environment.GetEnvironmentVariable("DESKTOP_AUTOSTART_ID") ?? string.Empty;
        return new(() => new(
            who,
            applicationId,
            startupId,
            OwnedBus.ConnectSystemAsync,
            OwnedBus.ConnectSessionAsync,
            new(AskApplication)));
    }

    /// <summary>Raises the session ending event on the dispatcher of the application.</summary>
    /// <param name="reason">The reason the session ends.</param>
    /// <returns>False when a handler canceled; true when the session may end, including when there is no application or it does not answer in time.</returns>
    internal static bool AskApplication(ReasonSessionEnding reason)
    {
        var application = Application.Current;
        if (application is null)
        {
            return true;
        }

        try
        {
            var timeout = TimeSpan.FromMilliseconds(AnswerTimeoutMilliseconds);
            return application.Dispatcher.Invoke(() => PresentationRuntime.NotifySessionEnding(reason), DispatcherPriority.Send, CancellationToken.None, timeout);
        }
        catch (TimeoutException)
        {
            // An application that does not answer is not allowed to keep the session from ending.
            return true;
        }
        catch (OperationCanceledException)
        {
            return true;
        }
    }
}
