// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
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

    /// <summary>The longest time that owner-thread work and pumping may take before a test fails.</summary>
    private static readonly TimeSpan OwnerTimeout = TimeSpan.FromSeconds(10);

    /// <summary>The real time that a pumping loop waits between dispatcher passes.</summary>
    private static readonly TimeSpan PumpInterval = TimeSpan.FromMilliseconds(5);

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
        return new(TestAssembly, resourceName, resources, presenter, clock);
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

    /// <summary>Pumps the current dispatcher until a condition holds, advancing the fake clock on each pass.</summary>
    /// <param name="condition">The condition to wait for.</param>
    /// <param name="clock">The fake clock to advance, or null when no fade is involved.</param>
    /// <param name="clockStep">The simulated time that each pass adds.</param>
    internal static void PumpUntil(Func<bool> condition, SplashScreenParityClock? clock, TimeSpan clockStep)
    {
        var started = Stopwatch.GetTimestamp();
        while (!condition() && Stopwatch.GetElapsedTime(started) < OwnerTimeout)
        {
            clock?.Advance(clockStep);
            Dispatcher.CurrentDispatcher.Pump();
            Thread.Sleep(PumpInterval);
        }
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
