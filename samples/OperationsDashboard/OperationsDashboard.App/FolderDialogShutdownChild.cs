// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Threading;
using Microsoft.Win32;

namespace OperationsDashboard.App;

/// <summary>Observes a real chooser only in an isolated mode of the showcase executable.</summary>
internal sealed class FolderDialogShutdownChild : IDisposable
{
    /// <summary>The exit status used when the isolated watchdog expires.</summary>
    private const int WatchdogExitCode = 124;

    /// <summary>The width of the isolated owner window.</summary>
    private const int OwnerWidth = 420;

    /// <summary>The height of the isolated owner window.</summary>
    private const int OwnerHeight = 180;

    /// <summary>The owner window's content margin.</summary>
    private const int OwnerMargin = 16;

    /// <summary>The delay lets the chooser appear before shutdown is requested.</summary>
    private static readonly TimeSpan ShutdownDelay = TimeSpan.FromSeconds(2);

    /// <summary>Bounds the child even if its parent disappears or native startup stalls.</summary>
    private static readonly TimeSpan WatchdogDelay = TimeSpan.FromSeconds(35);

    /// <summary>The application belonging only to this isolated instance.</summary>
    private readonly Application _application;

    /// <summary>The caller dispatcher whose lifecycle is observed.</summary>
    private readonly Dispatcher _dispatcher;

    /// <summary>The exclusively created observation journal.</summary>
    private readonly StreamWriter _journal;

    /// <summary>The shutdown request delivered while a modal loop is processing caller work.</summary>
    private readonly DispatcherTimer _request;

    /// <summary>The independently bounded process lifetime.</summary>
    private readonly Timer _watchdog;

    /// <summary>The actual original caller thread.</summary>
    private readonly Thread _caller = Thread.CurrentThread;

    /// <summary>The optional managed chooser owner.</summary>
    private Window? _owner;

    /// <summary>The native chooser currently observing acceptance.</summary>
    private OpenFolderDialog? _dialog;

    /// <summary>The acceptance callback count.</summary>
    private int _acceptances;

    /// <summary>The observed experiment failure status.</summary>
    private int _exitCode;

    /// <summary>Whether cleanup has already released the journal.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogShutdownChild"/> class.</summary>
    /// <param name="application">The isolated application.</param>
    /// <param name="receipt">The new observation journal path.</param>
    internal FolderDialogShutdownChild(Application application, string receipt)
    {
        _application = application;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _journal = new(new FileStream(receipt, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { AutoFlush = true };
        _request = new DispatcherTimer { Interval = ShutdownDelay };
        _request.Tick += RequestShutdown;
        _watchdog = new(static _ => Environment.Exit(WatchdogExitCode), null, WatchdogDelay, Timeout.InfiniteTimeSpan);
        AppDomain.CurrentDomain.ProcessExit += ProcessExit;
        _dispatcher.ShutdownStarted += ShutdownStarted;
        _dispatcher.ShutdownFinished += ShutdownFinished;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _request.Stop();
        _request.Tick -= RequestShutdown;
        _dispatcher.ShutdownStarted -= ShutdownStarted;
        _dispatcher.ShutdownFinished -= ShutdownFinished;
        if (_owner is not null)
        {
            _owner.Closing -= OwnerClosing;
            _owner.Closed -= OwnerClosed;
        }

        _watchdog.Dispose();
        AppDomain.CurrentDomain.ProcessExit -= ProcessExit;
        _journal.Dispose();
    }

    /// <summary>Starts a caller after application startup, retaining Application.Run on the app thread.</summary>
    /// <param name="application">The isolated application.</param>
    /// <param name="scenario">The caller lifetime.</param>
    /// <param name="receipt">The new receipt path.</param>
    internal static void Start(Application application, FolderDispatcherScenario scenario, string receipt)
    {
        application.Dispatcher.VerifyAccess();
        if (scenario is FolderDispatcherScenario.Owned or FolderDispatcherScenario.Ownerless)
        {
            new FolderDialogShutdownChild(application, receipt).Run(scenario);
            return;
        }

        _ = FolderDialogCaller.Start(
            () =>
            {
                using var experiment = new FolderDialogShutdownChild(application, receipt);
                experiment.Run(scenario);
                return experiment._exitCode;
            },
            exception => FolderDialogShutdownProtocol.ReportWorkerFailure(receipt, exception),
            exitCode => _ = application.Dispatcher.BeginInvoke(new Action(() => application.Shutdown(exitCode))));
    }

    /// <summary>Runs the chooser on the selected original caller.</summary>
    /// <param name="scenario">The caller lifetime and ownership.</param>
    internal void Run(FolderDispatcherScenario scenario)
    {
        var separateCaller = scenario is FolderDispatcherScenario.DirectCaller or FolderDispatcherScenario.FinishedCaller;
        try
        {
            Record($"Scenario={scenario}; Application.Run remains active on the isolated app thread; " +
                $"configured caller without Dispatcher.Run={separateCaller}; caller/app dispatcher same={ReferenceEquals(_dispatcher, _application.Dispatcher)}; " +
                $"caller thread={_caller.ManagedThreadId}; apartment={_caller.GetApartmentState()}");
            if (scenario == FolderDispatcherScenario.Owned)
            {
                ShowOwner();
            }

            _dialog = new OpenFolderDialog { Title = "Isolated folder dispatcher experiment", AddToRecent = false };
            _dialog.FolderOk += FolderOk;
            if (scenario == FolderDispatcherScenario.FinishedCaller)
            {
                FolderDialogCaller.FinishDispatcher(
                    () => Record("InvokeShutdown before ShowDialog-enter"),
                    () => Record("InvokeShutdown before ShowDialog-return"));
            }
            else
            {
                _request.Start();
            }

            Record("ShowDialog-enter");
            var result = _owner is null ? _dialog.ShowDialog() : _dialog.ShowDialog(_owner);
            Record($"ShowDialog-return result={result}; FolderOk callbacks={_acceptances}");
            if (!_dispatcher.HasShutdownStarted)
            {
                Record("The chooser returned before the scheduled request; requesting shutdown now.");
                _dispatcher.InvokeShutdown();
            }
        }
        catch (Exception exception)
        {
            _exitCode = 1;
            Record($"Experiment failed: {exception.GetType().Name}: {exception.Message}");
            if (!separateCaller)
            {
                _application.Shutdown(1);
                Dispose();
            }
        }
        finally
        {
            _request.Stop();
            if (_dialog is not null)
            {
                _dialog.FolderOk -= FolderOk;
            }
        }
    }

    /// <summary>Shows the optional owner for the isolated owned-chooser scenario.</summary>
    private void ShowOwner()
    {
        _owner = new Window { Title = "Isolated folder dispatcher owner", Width = OwnerWidth, Height = OwnerHeight };
        _owner.Content = new TextBlock
        {
            Text = "This isolated dispatcher will stop after two seconds. Choose a folder or cancel the chooser to finish.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new(OwnerMargin),
        };
        _owner.Closing += OwnerClosing;
        _owner.Closed += OwnerClosed;
        _owner.Show();
    }

    /// <summary>Requests only this isolated dispatcher's shutdown.</summary>
    /// <param name="sender">The request timer.</param>
    /// <param name="args">The timer notification.</param>
    private void RequestShutdown(object? sender, EventArgs args)
    {
        _request.Stop();
        Record("InvokeShutdown-enter");
        _dispatcher.InvokeShutdown();
        Record("InvokeShutdown-return; choose or cancel if the native chooser remains open");
    }

    /// <summary>Observes the original acceptance caller without changing its selection.</summary>
    /// <param name="sender">The chooser.</param>
    /// <param name="args">The acceptance transaction.</param>
    private void FolderOk(object? sender, CancelEventArgs args)
    {
        _acceptances++;
        Record($"FolderOk callback={_acceptances}; original caller={ReferenceEquals(_caller, Thread.CurrentThread)}");
    }

    /// <summary>Records the public started notification.</summary>
    /// <param name="sender">The isolated dispatcher.</param>
    /// <param name="args">The lifecycle notification.</param>
    private void ShutdownStarted(object? sender, EventArgs args) => Record("ShutdownStarted");

    /// <summary>Records deferred completion while preserving the journal for callback unwinding.</summary>
    /// <param name="sender">The isolated dispatcher.</param>
    /// <param name="args">The lifecycle notification.</param>
    private void ShutdownFinished(object? sender, EventArgs args)
    {
        Record("ShutdownFinished; flags are sampled inside the event before the finished flag is set");
    }

    /// <summary>Closes the journal only after process lifetime has finished.</summary>
    /// <param name="sender">The isolated process domain.</param>
    /// <param name="args">The exit notification.</param>
    private void ProcessExit(object? sender, EventArgs args) => _journal.Dispose();

    /// <summary>Distinguishes explicit window closing from native source retirement.</summary>
    /// <param name="sender">The chooser owner.</param>
    /// <param name="args">The close transaction.</param>
    private void OwnerClosing(object? sender, CancelEventArgs args) => Record("Owner.Closing");

    /// <summary>Records an explicit managed close if the chosen backend raises one.</summary>
    /// <param name="sender">The chooser owner.</param>
    /// <param name="args">The close notification.</param>
    private void OwnerClosed(object? sender, EventArgs args) => Record("Owner.Closed");

    /// <summary>Writes actual lifecycle flags rather than an expected outcome.</summary>
    /// <param name="message">The observed event.</param>
    private void Record(string message) => _journal.WriteLine(
        $"{message} | started={_dispatcher.HasShutdownStarted}, finished={_dispatcher.HasShutdownFinished}; " +
        $"app started={_application.Dispatcher.HasShutdownStarted}, app finished={_application.Dispatcher.HasShutdownFinished}; " +
        $"original caller={ReferenceEquals(_caller, Thread.CurrentThread)}");
}
