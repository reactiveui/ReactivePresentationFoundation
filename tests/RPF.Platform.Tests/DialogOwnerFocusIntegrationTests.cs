// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks dialog ownership through real platform hosts and their native focus backends.</summary>
[NotInParallel]
public sealed class DialogOwnerFocusIntegrationTests
{
    /// <summary>The secondary native window identity.</summary>
    private const ulong SecondaryIdentity = 2;

    /// <summary>Multiple active hosts select the uniquely focused owner, and unknown focus leaves the dialog ownerless.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultOwnerTracksNativeFocus()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("Windows resolves the default owner through the native active HWND.");
            return;
        }

        var observations = await RunScenario(explicitOnly: false);
        await Assert.That(observations[0]).IsEqualTo(new(true, false, true, true, true, true));
        await Assert.That(observations[1]).IsEqualTo(new(false, true, true, true, true, true));
        await Assert.That(observations[2]).IsEqualTo(new(false, false, true, true, true, true));
        await Assert.That(observations[3]).IsEqualTo(new(true, false, true, true, true, true));
    }

    /// <summary>An explicit owner takes precedence over the focused host on every platform.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitOwnerOverridesNativeFocus()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("The simulated backend does not provide a Windows HWND.");
            return;
        }

        var observations = await RunScenario(explicitOnly: true);
        await Assert.That(observations[0]).IsEqualTo(new(true, false, true, true, true, true));
    }

    /// <summary>Runs windows and dialog on their own dispatcher thread.</summary>
    /// <param name="explicitOnly">Whether to exercise only the explicit-owner overload.</param>
    /// <returns>Dialog observations in presentation order.</returns>
    private static Task<Observation[]> RunScenario(bool explicitOnly)
    {
        var completion = new TaskCompletionSource<Observation[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
            var previousApplication = current.GetValue(null);
            var previousFactory = PresentationRuntime.HostFactory;
            try
            {
                Observation[] result;
                try
                {
                    current.SetValue(null, null);
                    var main = new Window();
                    var secondary = new Window();
                    var mainBackend = new FocusBackend(1) { Focus = true };
                    var secondaryBackend = new FocusBackend(SecondaryIdentity) { Focus = false };
                    PresentationRuntime.HostFactory = new HostFactory(main, mainBackend, secondaryBackend);
                    var app = new Application { MainWindow = main, ShutdownMode = ShutdownMode.OnExplicitShutdown };
                    using var session = PresentationRuntime.StartExternalApplication(app);
                    _ = session.Pump();
                    main.Show();
                    secondary.Show();

                    var observations = new List<Observation>();
                    if (!explicitOnly)
                    {
                        observations.Add(Observe(main, secondary, explicitOwner: false));
                        mainBackend.Focus = false;
                        secondaryBackend.Focus = true;
                        observations.Add(Observe(main, secondary, explicitOwner: false));
                        mainBackend.Focus = null;
                        observations.Add(Observe(main, secondary, explicitOwner: false));
                    }

                    mainBackend.Focus = false;
                    secondaryBackend.Focus = true;
                    observations.Add(Observe(main, secondary, explicitOwner: true));
                    result = [.. observations];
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

    /// <summary>Records the enabled state during and after the dialog.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="secondary">The secondary window.</param>
    /// <param name="explicitOwner">Whether to pass the main window explicitly.</param>
    /// <returns>The observed states.</returns>
    private static Observation Observe(Window main, Window secondary, bool explicitOwner)
    {
        var mainDuring = true;
        var secondaryDuring = true;
        var mainOwner = false;
        var secondaryOwner = false;
        var ownerProperty = typeof(CommonDialog).GetProperty("DialogOwner", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ProbeDialog? dialog = null;
        dialog = new(() =>
        {
            mainDuring = main.IsEnabled;
            secondaryDuring = secondary.IsEnabled;
            var selected = ownerProperty.GetValue(dialog);
            mainOwner = ReferenceEquals(selected, main);
            secondaryOwner = ReferenceEquals(selected, secondary);
        });
        _ = explicitOwner ? dialog.ShowDialog(main) : dialog.ShowDialog();
        return new(mainOwner, secondaryOwner, mainDuring, secondaryDuring, main.IsEnabled, secondary.IsEnabled);
    }

    /// <summary>States observed during and after a modal presentation.</summary>
    /// <param name="MainOwner">Whether the main window is the dialog owner.</param>
    /// <param name="SecondaryOwner">Whether the secondary window is the dialog owner.</param>
    /// <param name="MainDuring">Main window enabled during presentation.</param>
    /// <param name="SecondaryDuring">Secondary window enabled during presentation.</param>
    /// <param name="MainAfter">Main window enabled afterward.</param>
    /// <param name="SecondaryAfter">Secondary window enabled afterward.</param>
    private readonly record struct Observation(bool MainOwner, bool SecondaryOwner, bool MainDuring, bool SecondaryDuring, bool MainAfter, bool SecondaryAfter);

    /// <summary>Creates real platform hosts backed by controllable native windows.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="mainBackend">The main native backend.</param>
    /// <param name="secondaryBackend">The secondary native backend.</param>
    private sealed class HostFactory(Window main, FocusBackend mainBackend, FocusBackend secondaryBackend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, ReferenceEquals(window, main) ? mainBackend : secondaryBackend);
    }

    /// <summary>Reports a live, active window with controllable keyboard focus.</summary>
    /// <param name="expectedIdentity">The expected native window identity.</param>
    private sealed class FocusBackend(ulong expectedIdentity) : InertWindowBackend, INativeWindowBackend, IDialogOwnerFocusBackend
    {
        /// <summary>Gets or sets the focus result.</summary>
        internal bool? Focus { get; set; }

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => expectedIdentity;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1 };
            return 0;
        }

        /// <inheritdoc />
        public new int IsActive(ulong handle) => 1;

        /// <inheritdoc />
        public bool? HasDialogOwnerFocus(ulong identity) => identity == expectedIdentity ? Focus : null;
    }

    /// <summary>Observes managed input state inside dialog presentation.</summary>
    /// <param name="probe">The callback invoked while showing.</param>
    private sealed class ProbeDialog(Action probe) : CommonDialog
    {
        /// <inheritdoc />
        public override void Reset() { }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            probe();
            return true;
        }
    }
}
