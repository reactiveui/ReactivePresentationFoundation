// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies application pumping and shutdown across independent windows.</summary>
[NotInParallel]
public sealed class MultiWindowTests
{
    /// <summary>The failure deadline for a stalled application loop.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The number of shown owner and child windows.</summary>
    private const int OwnerWindowCount = 2;

    /// <summary>The number of auxiliary pumps before closing.</summary>
    private const int AuxiliaryPumpLimit = 3;

    /// <summary>The explicitly requested exit code.</summary>
    private const int ExplicitExitCode = 17;

    /// <summary>Registers only shown windows and closes owned windows despite their cancellation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WindowRegistrationAndOwnerCloseFollowCompletedConstruction()
    {
        var completion = new TaskCompletionSource<(int BeforeShow, int AfterShow, int AfterClose, bool OwnedVisible)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var previousFactory = RPF.Presentation.PresentationRuntime.HostFactory;
        var currentField = typeof(Application).GetField("_current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application current field was not found.");
        var previousApplication = currentField.GetValue(null);
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                RPF.Presentation.PresentationRuntime.ActivateApplication(app);
                var owner = new Window();
                var child = new Window();
                var before = app.Windows.Count;
                RPF.Presentation.PresentationRuntime.HostFactory = new TestHostFactory(app, owner, child);
                owner.Show();
                child.Owner = owner;
                child.Show();
                child.Closing += static (_, args) => args.Cancel = true;
                var shown = app.Windows.Count;
                owner.Close();
                app.Shutdown();
                completion.SetResult((before, shown, app.Windows.Count, child.IsVisible));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(result.BeforeShow).IsEqualTo(0);
            await Assert.That(result.AfterShow).IsEqualTo(OwnerWindowCount);
            await Assert.That(result.AfterClose).IsEqualTo(0);
            await Assert.That(result.OwnedVisible).IsFalse();
        }
        finally
        {
            RPF.Presentation.PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
        }
    }

    /// <summary>Continues pumping auxiliary windows after the main window closes.</summary>
    /// <param name="mode">The shutdown policy.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(ShutdownMode.OnLastWindowClose)]
    [Arguments(ShutdownMode.OnMainWindowClose)]
    [Arguments(ShutdownMode.OnExplicitShutdown)]
    public async Task RunPumpsAllWindowsAndHonorsShutdownMode(ShutdownMode mode)
    {
        var completion = new TaskCompletionSource<(int ExitCode, int Pumps, int Windows)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var previousFactory = RPF.Presentation.PresentationRuntime.HostFactory;
        var previousExitCode = Environment.ExitCode;
        var currentField = typeof(Application).GetField("_current", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application current field was not found.");
        var previousApplication = currentField.GetValue(null);
        var thread = new Thread(() =>
        {
            try
            {
                var app = new Application { ShutdownMode = mode };
                RPF.Presentation.PresentationRuntime.ActivateApplication(app);
                var main = new Window();
                var auxiliary = new Window();
                var factory = new TestHostFactory(app, main, auxiliary);
                RPF.Presentation.PresentationRuntime.HostFactory = factory;
                app.MainWindow = main;
                auxiliary.Show();
                var exitCode = app.Run(main);
                completion.SetResult((exitCode, factory.AuxiliaryPumps, app.Windows.Count));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(result.Windows).IsEqualTo(0);
            await Assert.That(result.Pumps).IsEqualTo(mode == ShutdownMode.OnMainWindowClose ? 1 : AuxiliaryPumpLimit);
            await Assert.That(result.ExitCode).IsEqualTo(mode == ShutdownMode.OnExplicitShutdown ? ExplicitExitCode : 0);
        }
        finally
        {
            RPF.Presentation.PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
            Environment.ExitCode = previousExitCode;
        }
    }

    /// <summary>Creates hosts whose lifecycle advances only when pumped.</summary>
    /// <param name="application">The application.</param>
    /// <param name="main">The main window.</param>
    /// <param name="auxiliary">The auxiliary window.</param>
    private sealed class TestHostFactory(Application application, Window main, Window auxiliary) : IPresentationHostFactory
    {
        /// <summary>Gets the auxiliary pump count.</summary>
        public int AuxiliaryPumps { get; private set; }

        /// <summary>Creates a controllable window host.</summary>
        /// <param name="window">The window.</param>
        /// <returns>The host.</returns>
        public IWindowHost Create(Window window) => new TestHost(() =>
        {
            if (ReferenceEquals(window, main))
            {
                main.Close();
            }
            else if (ReferenceEquals(window, auxiliary))
            {
                AuxiliaryPumps++;
                if (AuxiliaryPumps != AuxiliaryPumpLimit)
                {
                    return;
                }

                auxiliary.Close();
                if (application.ShutdownMode == ShutdownMode.OnExplicitShutdown)
                {
                    application.Shutdown(ExplicitExitCode);
                }
            }
        });
    }

    /// <summary>Provides a deterministic host without a native display.</summary>
    /// <param name="pump">The pump callback.</param>
    private sealed class TestHost(Action pump) : IWindowHost
    {
        /// <summary>Gets whether the host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the topmost flag.</summary>
        public bool Topmost { get; set; }

        /// <summary>Opens the host.</summary>
        public void Show() => IsOpen = true;

        /// <summary>Advances the lifecycle.</summary>
        public void Pump() => pump();

        /// <summary>Receives invalidation.</summary>
        public void Invalidate() { }

        /// <summary>Closes the host.</summary>
        public void Dispose() => IsOpen = false;
    }
}
