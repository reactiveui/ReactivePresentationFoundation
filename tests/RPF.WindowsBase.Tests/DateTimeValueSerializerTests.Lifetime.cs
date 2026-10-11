// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that a fixed builtin cannot keep application graphs alive.</summary>
public sealed partial class DateTimeValueSerializerTests
{
    /// <summary>The full-collection observation bound.</summary>
    private const int CollectionCycles = 12;

    /// <summary>The intentional application roots used only as a positive lifetime control.</summary>
    private static object[]? _lifetimeRoots;

    /// <summary>Unused contexts and prior values are released while their calling thread remains alive.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task BuiltinDoesNotRetainContextOrPriorValues()
    {
        var observations = new CallbackObservations();
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        WeakReference[]? references = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                references = CreateLifetimeReferences(observations);
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                ready.Set();
            }

            _ = release.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        }) { IsBackground = true };
        worker.Start();
        var joined = false;
        try
        {
            observations.Record(ready.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)), "The lifetime worker must finish setup.");
            if (failure is not null)
            {
                throw failure;
            }

            var weak = references ?? throw new InvalidOperationException("The lifetime exercise did not run.");
            observations.Record(HasLifetimeRoots(), "The positive-control roots must be installed before collection.");
            CollectLifetime();
            observations.Record(Array.TrueForAll(weak, static reference => reference.IsAlive), "Intentional caller roots must keep every observed object alive.");
            ClearLifetimeRoots();
            CollectLifetime();
            observations.Record(worker.IsAlive, "Collection is measured before the physical worker exits.");
            observations.Record(Array.TrueForAll(weak, static reference => !reference.IsAlive), "A fixed builtin cannot retain contexts, rejected objects or prior boxed values.");
        }
        finally
        {
            ClearLifetimeRoots();
            release.Set();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        }

        observations.Record(joined, "The background lifetime worker must finish cleanup.");
        await observations.VerifyAsync();
    }

    /// <summary>Calls the builtin from a separate frame without leaving strong targets on the idle caller.</summary>
    /// <param name="observations">The already evaluated callback conditions.</param>
    /// <returns>Weak observations of application-owned arguments.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateLifetimeReferences(CallbackObservations observations)
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(DateTime)) ?? throw new InvalidOperationException();
        var context = new DateContext();
        var rejected = new HostileValue();
        object date = UtcValue;
        observations.Record(serializer.CanConvertFromString("invalid", context), "Capabilities accept non-null text without services.");
        observations.Record(!serializer.CanConvertToString(rejected, context), "The wrong value kind is rejected without callbacks.");
        observations.Record(serializer.ConvertToString(date, context) == CanonicalText, "The supplied boxed value is actually consumed.");
        observations.Record(context.Calls == 0 && rejected.Calls == 0, "No application callback was invoked.");
        _lifetimeRoots = [context, rejected, date];
        return [new(context), new(rejected), new(date)];
    }

    /// <summary>Releases the intentional roots from a frame that returns before collection.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ClearLifetimeRoots() => _lifetimeRoots = null;

    /// <summary>Observes the positive-control state without returning a strong target to the collector frame.</summary>
    /// <returns>Whether the deliberate roots are installed.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool HasLifetimeRoots() => _lifetimeRoots is not null;

    /// <summary>Checks weak observations across several full collection cycles.</summary>
    [SuppressMessage("PerformanceSharp", "PSH1021", Justification = "Forced collections are required to distinguish positive held roots from released application arguments in this lifetime test.")]
    private static void CollectLifetime()
    {
        for (var attempt = 0; attempt < CollectionCycles; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }
}
