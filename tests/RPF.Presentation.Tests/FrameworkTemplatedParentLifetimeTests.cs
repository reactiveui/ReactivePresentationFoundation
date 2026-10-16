// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks template-origin lifetime and the existing RPF owner-thread boundary.</summary>
[NotInParallel]
public sealed class FrameworkTemplatedParentLifetimeTests
{
    /// <summary>The finite worker-thread wait.</summary>
    private const int JoinSeconds = 5;

    /// <summary>The bounded deterministic collection rounds.</summary>
    private const int CollectionRounds = 3;

    /// <summary>A retired template part and its binding release the owner after a held-root control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedPartReleasesRetiredOwnerAfterHeldControl()
    {
        var graph = CreateRetiredGraph();
        CollectReleasedFrames();
        var held = graph.Owner.IsAlive;
        ReleaseOwner(graph);
        CollectReleasedFrames();
        var released = !graph.Owner.IsAlive;
        var origin = graph.Part.TemplatedParent;
        GC.KeepAlive(graph.Part);
        await Assert.That(held).IsTrue();
        await Assert.That(released).IsTrue();
        await Assert.That(origin).IsNull();
    }

    /// <summary>The signature repair preserves the existing read policy and guarded template mutation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignReadPreservesExistingPolicyAndMutationRejects()
    {
        var owner = new Control();
        Exception? readFailure = null;
        Exception? mutationFailure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = owner.TemplatedParent;
            }
            catch (Exception exception)
            {
                readFailure = exception;
            }

            try
            {
                _ = owner.ApplyTemplate();
            }
            catch (Exception exception)
            {
                mutationFailure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        var joined = thread.Join(TimeSpan.FromSeconds(JoinSeconds));
        await Assert.That(joined).IsTrue();
        await Assert.That(readFailure).IsNull();
        await Assert.That(mutationFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Creates a real retired template with a live relative binding and an explicit held owner.</summary>
    /// <returns>The graph observation.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static RetiredGraph CreateRetiredGraph()
    {
        var part = new Border();
        _ = part.SetBinding(UIElement.OpacityProperty, new Binding(nameof(UIElement.Opacity))
        {
            RelativeSource = new(RelativeSourceMode.TemplatedParent),
        });
        var owner = new Control { Template = new ControlTemplate { Factory = _ => part } };
        _ = owner.ApplyTemplate();
        owner.Template = null;
        return new(new WeakReference(owner), part, owner);
    }

    /// <summary>Removes the positive root in a separately released frame.</summary>
    /// <param name="graph">The graph observation.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReleaseOwner(RetiredGraph graph) => graph.Hold = null;

    /// <summary>Collects only after the allocating and releasing frames have returned.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "Forced collection distinguishes a held owner from a released owner while the bound template part remains alive.")]
    private static void CollectReleasedFrames()
    {
        for (var round = 0; round < CollectionRounds; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Retains the actual template part separately from its retired owner.</summary>
    /// <param name="owner">The weak owner observation.</param>
    /// <param name="part">The retained part.</param>
    /// <param name="hold">The positive owner root.</param>
    private sealed class RetiredGraph(WeakReference owner, Border part, Control hold)
    {
        /// <summary>Gets the weak retired owner.</summary>
        internal WeakReference Owner { get; } = owner;

        /// <summary>Gets the actual retained part and its binding.</summary>
        internal Border Part { get; } = part;

        /// <summary>Gets or sets the explicit positive owner root.</summary>
        internal Control? Hold { get; set; } = hold;
    }
}
