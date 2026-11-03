// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks managed default dialog owner selection and its modal lifetime.</summary>
[NotInParallel]
public sealed class CommonDialogActiveOwnerTests
{
    /// <summary>The expected probe failure.</summary>
    private const string DialogFailure = "dialog failure";

    /// <summary>The native Windows owner path does not use the managed resolver.</summary>
    private const string WindowsOwnerPath = "Windows uses the native active HWND path.";

    /// <summary>Selection follows activation changes rather than the main window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverTracksActiveWindow()
    {
        var (secondarySelected, mainSelected, ambiguous, noSelection) = await RunScenario(static (app, main, secondary, mainHost, secondaryHost) =>
        {
            secondaryHost.Active = true;
            var secondarySelected = ReferenceEquals(Resolve(app), secondary);
            secondaryHost.Active = false;
            mainHost.Active = true;
            var mainSelected = ReferenceEquals(Resolve(app), main);
            secondaryHost.Active = true;
            var ambiguous = Resolve(app) is null;
            secondaryHost.Active = false;
            mainHost.Active = false;
            return (secondarySelected, mainSelected, ambiguous, Resolve(app) is null);
        });

        await Assert.That(secondarySelected).IsTrue();
        await Assert.That(mainSelected).IsTrue();
        await Assert.That(ambiguous).IsTrue();
        await Assert.That(noSelection).IsTrue();
    }

    /// <summary>Focus disambiguates active windows only when every candidate reports a definite state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverDisambiguatesActiveWindowsUsingKnownFocus()
    {
        var (mainSelected, secondarySelected, unknown, neither, duplicate, uniqueActive, focusNotQueried, hiddenIgnored, closedIgnored) = await RunScenario(
            static (app, main, secondary, mainHost, secondaryHost) =>
        {
            mainHost.Active = true;
            secondaryHost.Active = true;
            mainHost.Focus = true;
            secondaryHost.Focus = false;
            var mainSelected = ReferenceEquals(Resolve(app), main);
            mainHost.Focus = false;
            secondaryHost.Focus = true;
            var secondarySelected = ReferenceEquals(Resolve(app), secondary);
            mainHost.Focus = null;
            var unknown = Resolve(app) is null;
            mainHost.Focus = false;
            secondaryHost.Focus = false;
            var neither = Resolve(app) is null;
            mainHost.Focus = true;
            secondaryHost.Focus = true;
            var duplicate = Resolve(app) is null;
            mainHost.Focus = null;
            secondaryHost.Active = false;
            var previousFocusReads = mainHost.FocusReads;
            var uniqueActive = ReferenceEquals(Resolve(app), main);
            var focusNotQueried = mainHost.FocusReads == previousFocusReads;
            secondaryHost.Active = true;
            secondary.Visibility = Visibility.Hidden;
            var hiddenIgnored = ReferenceEquals(Resolve(app), main);
            secondary.Show();
            secondaryHost.Dispose();
            return (mainSelected, secondarySelected, unknown, neither, duplicate, uniqueActive, focusNotQueried, hiddenIgnored, ReferenceEquals(Resolve(app), main));
        });

        await Assert.That(mainSelected).IsTrue();
        await Assert.That(secondarySelected).IsTrue();
        await Assert.That(unknown).IsTrue();
        await Assert.That(neither).IsTrue();
        await Assert.That(duplicate).IsTrue();
        await Assert.That(uniqueActive).IsTrue();
        await Assert.That(focusNotQueried).IsTrue();
        await Assert.That(hiddenIgnored).IsTrue();
        await Assert.That(closedIgnored).IsTrue();
    }

    /// <summary>A host without focus reporting keeps multiple active owners ambiguous.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverRequiresEveryActiveHostToReportFocus()
    {
        var ambiguous = await RunScenario(
            static (app, main, secondary, mainHost, secondaryHost) =>
            {
                mainHost.Active = true;
                secondaryHost.Active = true;
                secondaryHost.Focus = true;
                return Resolve(app) is null;
            },
            noFocusMain: true);

        await Assert.That(ambiguous).IsTrue();
    }

    /// <summary>The focus-selected owner is disabled for the duration of the dialog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowDialogDisablesFocusSelectedOwner()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOwnerPath);
            return;
        }

        var (mainDuring, secondaryDuring, secondaryAfter) = await RunScenario(static (app, main, secondary, mainHost, secondaryHost) =>
        {
            mainHost.Active = true;
            secondaryHost.Active = true;
            mainHost.Focus = false;
            secondaryHost.Focus = true;
            var mainDuring = false;
            var secondaryDuring = true;
            var dialog = new ProbeDialog(() =>
            {
                mainDuring = main.IsEnabled;
                secondaryDuring = secondary.IsEnabled;
                return true;
            });
            _ = dialog.ShowDialog();
            return (mainDuring, secondaryDuring, secondary.IsEnabled);
        });

        await Assert.That(mainDuring).IsTrue();
        await Assert.That(secondaryDuring).IsFalse();
        await Assert.That(secondaryAfter).IsTrue();
    }

    /// <summary>Hidden and closed capable hosts do not supply an active owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverIgnoresHiddenAndClosedHosts()
    {
        var (hiddenIgnored, closedIgnored) = await RunScenario(
            static (app, main, secondary, mainHost, secondaryHost) =>
        {
            secondaryHost.Active = true;
            secondary.Visibility = Visibility.Hidden;
            var hiddenIgnored = Resolve(app) is null;
            secondary.Show();
            secondaryHost.Dispose();
            return (hiddenIgnored, Resolve(app) is null);
        });

        await Assert.That(hiddenIgnored).IsTrue();
        await Assert.That(closedIgnored).IsTrue();
    }

    /// <summary>Without a visible open activation-capable host, the visible main window is used.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResolverFallsBackOnlyWhenNoVisibleOpenHostCanReportActivation()
    {
        var fallback = await RunScenario(static (app, main, secondary, mainHost, secondaryHost) => ReferenceEquals(Resolve(app), main), plainMain: true, plainSecondary: true);
        var (hiddenCapableFallback, closedCapableFallback, hiddenMainIgnored) = await RunScenario(
            static (app, main, secondary, mainHost, secondaryHost) =>
        {
            secondaryHost.Active = true;
            secondary.Visibility = Visibility.Hidden;
            var hidden = ReferenceEquals(Resolve(app), main);
            secondary.Show();
            secondaryHost.Dispose();
            var closed = ReferenceEquals(Resolve(app), main);
            main.Visibility = Visibility.Hidden;
            return (hidden, closed, Resolve(app) is null);
        },
            plainMain: true);

        await Assert.That(fallback).IsTrue();
        await Assert.That(hiddenCapableFallback).IsTrue();
        await Assert.That(closedCapableFallback).IsTrue();
        await Assert.That(hiddenMainIgnored).IsTrue();
    }

    /// <summary>The selected managed window is disabled while presenting and restored on success or failure.</summary>
    /// <param name="fail">Whether the dialog throws during presentation.</param>
    /// <param name="passNull">Whether the null-owner overload is used.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, true)]
    public async Task ShowDialogDisablesAndRestoresActiveOwner(bool fail, bool passNull)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOwnerPath);
            return;
        }

        var (mainDuring, secondaryDuring, secondaryAfter, message, ownerCleared) = await RunScenario((app, main, secondary, mainHost, secondaryHost) =>
        {
            secondaryHost.Active = true;
            var mainDuring = false;
            var secondaryDuring = true;
            var ownerProperty = typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var dialog = new ProbeDialog(() =>
            {
                mainDuring = main.IsEnabled;
                secondaryDuring = secondary.IsEnabled;
                return fail ? throw new InvalidOperationException(DialogFailure) : true;
            });
            string? message = null;
            try
            {
                _ = passNull ? dialog.ShowDialog(null!) : dialog.ShowDialog();
            }
            catch (InvalidOperationException exception) when (exception.Message == DialogFailure)
            {
                message = exception.Message;
            }

            return (mainDuring, secondaryDuring, secondary.IsEnabled, message, ownerProperty.GetValue(dialog) is null);
        });

        await Assert.That(mainDuring).IsTrue();
        await Assert.That(secondaryDuring).IsFalse();
        await Assert.That(secondaryAfter).IsTrue();
        await Assert.That(message).IsEqualTo(fail ? DialogFailure : null);
        await Assert.That(ownerCleared).IsTrue();
    }

    /// <summary>A dialog on another dispatcher does not use the current application's owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignDispatcherDoesNotUseApplicationOwner()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOwnerPath);
            return;
        }

        var (ownerAbsent, mainEnabled) = await RunScenario(static (app, main, secondary, mainHost, secondaryHost) =>
        {
            mainHost.Active = true;
            var ownerAbsent = false;
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var property = typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!;
                    ProbeDialog? dialog = null;
                    dialog = new(() =>
                    {
                        ownerAbsent = property.GetValue(dialog) is null;
                        return true;
                    });
                    _ = dialog.ShowDialog();
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            }) { IsBackground = true };
            thread.Start();
            thread.Join();
            if (failure is not null)
            {
                throw new InvalidOperationException("Foreign dispatcher probe failed.", failure);
            }

            return (ownerAbsent, main.IsEnabled);
        });

        await Assert.That(ownerAbsent).IsTrue();
        await Assert.That(mainEnabled).IsTrue();
    }

    /// <summary>Invokes the managed resolver.</summary>
    /// <param name="app">The application being inspected.</param>
    /// <returns>The selected owner.</returns>
    private static Window? Resolve(Application app) => (Window?)typeof(CommonDialog)
        .GetMethod("FindDefaultManagedOwner", BindingFlags.Static | BindingFlags.NonPublic)!
        .Invoke(null, [app]);

    /// <summary>Runs the scenario with an isolated application and host factory.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="operation">The synchronous scenario.</param>
    /// <param name="plainMain">Whether the main host lacks activation capability.</param>
    /// <param name="plainSecondary">Whether the secondary host lacks activation capability.</param>
    /// <param name="noFocusMain">Whether the main host lacks focus reporting.</param>
    /// <returns>The observations.</returns>
    private static Task<T> RunScenario<T>(Func<Application, Window, Window, ActiveHost, ActiveHost, T> operation, bool plainMain = false, bool plainSecondary = false, bool noFocusMain = false)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
            var previousApplication = current.GetValue(null);
            var previousFactory = PresentationRuntime.HostFactory;
            try
            {
                T result;
                try
                {
                    current.SetValue(null, null);
                    var main = new Window();
                    var secondary = new Window();
                    var mainHost = new ActiveHost();
                    var secondaryHost = new ActiveHost();
                    IWindowHost selectedMainHost = noFocusMain ? new NoFocusHost(mainHost) : mainHost;
                    PresentationRuntime.HostFactory = new HostFactory(main, plainMain ? new PlainHost() : selectedMainHost, plainSecondary ? new PlainHost() : secondaryHost);
                    var app = new Application { MainWindow = main, ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    using var session = PresentationRuntime.StartExternalApplication(app);
                    _ = session.Pump();
                    main.Show();
                    secondary.Show();
                    result = operation(app, main, secondary, mainHost, secondaryHost);
                }
                finally
                {
                    PresentationRuntime.HostFactory = previousFactory;
                    current.SetValue(null, previousApplication);
                }

                completion.SetResult(result);
            }
            catch (Exception exception)
            {
                _ = completion.TrySetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>Maps windows to test hosts.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="mainHost">The main host.</param>
    /// <param name="secondaryHost">The secondary host.</param>
    private sealed class HostFactory(Window main, IWindowHost mainHost, IWindowHost secondaryHost) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => ReferenceEquals(window, main) ? mainHost : secondaryHost;
    }

    /// <summary>A host exposing controllable activation state.</summary>
    private sealed class ActiveHost : IActiveWindowHost, IDialogOwnerFocusHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public bool IsActive => Active;

        /// <inheritdoc />
        public bool? HasDialogOwnerFocus
        {
            get
            {
                FocusReads++;
                return Focus;
            }
        }

        /// <summary>Gets or sets the activation state reported to the resolver.</summary>
        internal bool Active { get; set; }

        /// <summary>Gets or sets the reported focus state.</summary>
        internal bool? Focus { get; set; }

        /// <summary>Gets the number of focus state queries.</summary>
        internal int FocusReads { get; private set; }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

        /// <inheritdoc />
        public void Pump() { }

        /// <inheritdoc />
        public void Invalidate() { }
    }

    /// <summary>Forwards activation without exposing focus reporting.</summary>
    /// <param name="inner">The underlying controllable host.</param>
    private sealed class NoFocusHost(ActiveHost inner) : IActiveWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen => inner.IsOpen;

        /// <inheritdoc />
        public bool Topmost { get => inner.Topmost; set => inner.Topmost = value; }

        /// <inheritdoc />
        public bool IsActive => inner.IsActive;

        /// <inheritdoc />
        public void Show() => inner.Show();

        /// <inheritdoc />
        public void Dispose() => inner.Dispose();

        /// <inheritdoc />
        public void Pump() => inner.Pump();

        /// <inheritdoc />
        public void Invalidate() => inner.Invalidate();
    }

    /// <summary>A host without activation reporting.</summary>
    private sealed class PlainHost : IWindowHost
    {
        /// <inheritdoc />
        public bool IsOpen { get; private set; }

        /// <inheritdoc />
        public bool Topmost { get; set; }

        /// <inheritdoc />
        public void Show() => IsOpen = true;

        /// <inheritdoc />
        public void Dispose() => IsOpen = false;

        /// <inheritdoc />
        public void Pump() { }

        /// <inheritdoc />
        public void Invalidate() { }
    }

    /// <summary>A dialog that delegates presentation to a test probe.</summary>
    /// <param name="operation">The presentation probe.</param>
    private sealed class ProbeDialog(Func<bool> operation) : CommonDialog
    {
        /// <inheritdoc />
        public override void Reset() { }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner) => operation();
    }
}
