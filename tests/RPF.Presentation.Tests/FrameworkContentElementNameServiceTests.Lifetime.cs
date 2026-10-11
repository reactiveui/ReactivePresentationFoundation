// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that lookup adds no retained scope-owner relationship.</summary>
public sealed partial class FrameworkContentElementNameServiceTests
{
    /// <summary>The finite full-collection attempt count.</summary>
    private const int CollectionRounds = 4;

    /// <summary>An external scope or a detached retained receiver does not retain a retired owner after lookup.</summary>
    /// <param name="parented">Whether to retain detached content after retiring its visual scope owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NameLookupDoesNotRetainReceiverOrDetachedParent(bool parented)
    {
        var retention = CreateRetention(parented);
        CollectReleasedFrames();
        var held = ObserveAndReleaseOwner(retention);
        CollectReleasedFrames();
        var released = !retention.WeakOwner.IsAlive;
        GC.KeepAlive(retention.Scope);
        GC.KeepAlive(retention.RetainedChild);
        await Assert.That(retention.Found).IsTrue();
        await Assert.That(held).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Returns the setup frame with a deliberate strong owner positive control.</summary>
    /// <param name="parented">Whether to detach a retained child before returning.</param>
    /// <returns>The retained storage and weak owner witness.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static OwnerRetention CreateRetention(bool parented)
    {
        var target = new Paragraph();
        var scope = new NameScope();
        var expected = new object();
        scope.RegisterName(ValueName, expected);
        if (!parented)
        {
            NameScope.SetNameScope(target, scope);
            return new()
            {
                Owner = target,
                WeakOwner = new(target),
                Scope = scope,
                Found = ReferenceEquals(target.FindName(ValueName), expected),
            };
        }

        var owner = new ContentControl { Content = target };
        NameScope.SetNameScope(owner, scope);
        var found = ReferenceEquals(target.FindName(ValueName), expected);
        owner.Content = null;
        return new()
        {
            Owner = owner,
            WeakOwner = new(owner),
            Scope = scope,
            RetainedChild = target,
            Found = found && target.Parent is null,
        };
    }

    /// <summary>Observes the held owner and returns the release frame before collecting it.</summary>
    /// <param name="retention">The held-owner positive-control fixture.</param>
    /// <returns>Whether the owner remained alive before release.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool ObserveAndReleaseOwner(OwnerRetention retention)
    {
        var held = retention.WeakOwner.IsAlive;
        GC.KeepAlive(retention.Owner);
        retention.Owner = null;
        return held;
    }

    /// <summary>Collects after setup/release frames have returned without imposing product lifecycle hooks.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage("Performance", "PSH1021", Justification = "Bounded forced collection validates release after a held-owner positive control.")]
    private static void CollectReleasedFrames()
    {
        for (var round = 0; round < CollectionRounds; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }

    /// <summary>Keeps only explicitly declared test roots and the weak owner observation.</summary>
    private sealed class OwnerRetention
    {
        /// <summary>Gets or sets the deliberate owner root.</summary>
        internal object? Owner { get; set; }

        /// <summary>Gets the weak witness without retaining its target.</summary>
        internal required WeakReference WeakOwner { get; init; }

        /// <summary>Gets the external standalone scope retained throughout collection.</summary>
        internal required NameScope Scope { get; init; }

        /// <summary>Gets the retained detached receiver when this case has one.</summary>
        internal FrameworkContentElement? RetainedChild { get; init; }

        /// <summary>Gets whether an actual name-service call found its registration before retirement.</summary>
        internal bool Found { get; init; }
    }
}
