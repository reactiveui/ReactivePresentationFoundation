// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Owner-thread, pumping and construction helpers shared by the SplashScreen parity tests.</summary>
internal static class SplashScreenParityHelpers
{
    /// <summary>The image resource name that the tests show, in the mixed case that the constructor lower-cases.</summary>
    internal const string ImageResourceName = "Splash.PNG";

    /// <summary>The longest time that owner-thread work may take before a test fails. Waits end on events, so this is only a failure bound.</summary>
    private static readonly TimeSpan OwnerTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Gets the assembly that the tests use as the splash screen resource assembly.</summary>
    internal static Assembly TestAssembly => typeof(SplashScreenParityHelpers).Assembly;

    /// <summary>Creates the image bytes that the fake resources provide, which begin with a PNG signature.</summary>
    /// <returns>A new array of image bytes.</returns>
    internal static byte[] CreateImage() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>Creates a splash screen that uses the supplied fakes.</summary>
    /// <param name="resources">The fake resources.</param>
    /// <param name="presenter">The fake presenter, or null when the platform provides none.</param>
    /// <param name="clock">The fake clock.</param>
    /// <param name="resourceName">The resource name to show.</param>
    /// <returns>The splash screen.</returns>
    internal static SplashScreen Create(SplashScreenParityResources resources, SplashScreenParityPresenter? presenter, SplashScreenParityClock clock, string resourceName = ImageResourceName)
    {
        return new(TestAssembly, resourceName, resources, () => presenter, clock);
    }

    /// <summary>Runs an action on a dedicated dispatcher thread and waits for it to finish.</summary>
    /// <param name="action">The action to run.</param>
    internal static void RunOnOwner(Action action)
    {
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        })
        { IsBackground = true };
        owner.Start();
        if (!owner.Join(OwnerTimeout))
        {
            throw new TimeoutException("The splash screen owner thread did not finish within its timeout.");
        }

        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>
    /// Runs the current dispatcher until the condition holds. The surface raises its change event on every activation,
    /// opacity change and disposal, so the frame ends on the event that satisfies the condition and nothing polls.
    /// </summary>
    /// <param name="surface">The surface whose change event ends the frame.</param>
    /// <param name="condition">The condition to wait for.</param>
    internal static void PushFrameUntil(SplashScreenParitySurface surface, Func<bool> condition)
    {
        if (condition())
        {
            return;
        }

        var frame = new DispatcherFrame();
        var timedOut = false;
        var timeout = new DispatcherTimer { Interval = OwnerTimeout };
        timeout.Tick += (_, _) =>
        {
            timedOut = true;
            frame.Continue = false;
        };

        // A frame that has timed out stays stopped, so a later change cannot restart it.
        EventHandler<EventArgs> onChanged = (_, _) => frame.Continue &= !condition();

        surface.Changed += onChanged;
        timeout.Start();
        try
        {
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            surface.Changed -= onChanged;
            timeout.Stop();
        }

        if (!timedOut)
        {
            return;
        }

        throw new TimeoutException("The splash screen did not reach the awaited state within its timeout.");
    }

    /// <summary>Captures the exception that an action throws.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The exception, or null when the action completes.</returns>
    internal static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
