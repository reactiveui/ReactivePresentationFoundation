// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks animation-phase cleanup while a live owner thread remains idle.</summary>
public sealed partial class AnimationPublicationAuthorityTests
{
    /// <summary>Bounds setup on the independently running owner thread.</summary>
    private const int LifetimeSetupSeconds = 5;

    /// <summary>Completed animation attempts must not retain targets through the shared TLS chain.</summary>
    [Test]
    public void IdleLiveThreadCollectsCompletedAnimationTargets()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        WeakReference[] weak = [];
        List<AnimationClock> clocks = [];
        var root = new LifetimeRoot();
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                (weak, clocks) = CreateLifetimeTargets(root);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                ready.Set();
            }

            release.Wait();
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        }) { IsBackground = true };
        thread.Start();
        try
        {
            Check(ready.Wait(TimeSpan.FromSeconds(LifetimeSetupSeconds)), "Lifetime setup must finish on its live owner thread.");
            failure?.Throw();
            CollectTargets();
            for (var index = 0; index < weak.Length - 1; index++)
            {
                Check(!weak[index].IsAlive, "Success, nesting, failure and rejection must release their owners while clocks remain alive.");
            }

            Check(weak[^1].IsAlive, "The explicit retained-owner control must remain alive.");
            root.Value = null;
            CollectTargets();
            Check(!weak[^1].IsAlive, "Releasing the positive control must allow collection.");
            Check(thread.IsAlive, "Collection must occur before the owner thread exits.");
            GC.KeepAlive(clocks);
        }
        finally
        {
            release.Set();
            Check(thread.Join(TimeSpan.FromSeconds(OwnerThreadSeconds)), "The released lifetime thread must finish within its deadline.");
        }
    }

    /// <summary>Creates completed targets without keeping their construction stack alive.</summary>
    /// <param name="root">The explicit retained-owner control.</param>
    /// <returns>Weak targets and intentionally retained shared timing sources.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference[] Weak, List<AnimationClock> Clocks) CreateLifetimeTargets(LifetimeRoot root)
    {
        var clocks = new List<AnimationClock>();
        var targets = new List<WeakReference>();
        foreach (var mode in new[] { "success", "nested", "failure", "rejected" })
        {
            targets.Add(CreateLifetimeTarget(mode, clocks));
        }

        root.Value = new();
        targets.Add(new(root.Value));
        return (targets.ToArray(), clocks);
    }

    /// <summary>Completes one real admission path before returning only a weak owner.</summary>
    /// <param name="mode">The observed path.</param>
    /// <param name="clocks">The independently retained clocks.</param>
    /// <returns>The weak owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateLifetimeTarget(string mode, List<AnimationClock> clocks)
    {
        var owner = new Owner();
        var clock = Clock(NewValue);
        clocks.Add(clock);
        if (mode == "nested")
        {
            owner.ReadHook = () => owner.ApplyAnimationClock(Owner.ValueProperty, clock);
            owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
        }
        else if (mode == "failure")
        {
            owner.ApplyAnimationClock(Owner.ValueProperty, Clock(OldValue));
            owner.ThrowCoercion = true;
            Expect<ProbeFailure>(() => owner.ApplyAnimationClock(Owner.ValueProperty, clock));
            owner.ThrowCoercion = false;
        }
        else if (mode == "rejected")
        {
            Expect<ArgumentException>(() => owner.ApplyAnimationClock(Owner.ValueProperty, new StringAnimation().CreateClock()));
        }
        else
        {
            owner.ApplyAnimationClock(Owner.ValueProperty, clock);
        }

        return new(owner);
    }

    /// <summary>Forces collection to expose an unintended live-thread phase root.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "This lifetime regression requires explicit collection while the owner thread and clocks remain alive.")]
    private static void CollectTargets()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Provides a deliberate strong owner for the positive lifetime control.</summary>
    private sealed class LifetimeRoot
    {
        /// <summary>Gets or sets the intentionally retained owner.</summary>
        internal Owner? Value { get; set; }
    }
}
