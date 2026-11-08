// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Validation.FreezableFreezeOracle;

/// <summary>Checks mutation and thread access during native freezing.</summary>
public sealed class FreezableFreezeMutationTests
{
    /// <summary>Checks the observed native behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildChangedReplacesLaterChild()
    {
        var first = new Node();
        var original = new Node();
        var replacement = new Node();
        var owner = new Node { First = first, Second = original };
        first.Changed += (_, _) => owner.Second = replacement;
        var outcome = Capture(() => owner.Freeze());
        var actual = $"{outcome}|owner:{owner.IsFrozen}|first:{first.IsFrozen}|original:{original.IsFrozen}|" +
            $"replacement:{replacement.IsFrozen}|currentReplacement:{ReferenceEquals(owner.Second, replacement)}";
        await Assert.That(actual).IsEqualTo("ok|owner:True|first:True|original:False|replacement:True|currentReplacement:True");
    }

    /// <summary>Checks the observed native behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildChangedAddsLaterChild()
    {
        var first = new Node();
        var added = new Node();
        var owner = new Node { First = first };
        first.Changed += (_, _) => owner.Second = added;
        var outcome = Capture(() => owner.Freeze());
        var actual = $"{outcome}|owner:{owner.IsFrozen}|first:{first.IsFrozen}|added:{added.IsFrozen}|currentAdded:{ReferenceEquals(owner.Second, added)}";
        await Assert.That(actual).IsEqualTo("ok|owner:True|first:True|added:False|currentAdded:True");
    }

    /// <summary>Checks the observed native behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildChangedReentersOwnerFreeze()
    {
        var first = new Node();
        var second = new Node();
        var owner = new Node { First = first, Second = second };
        var calls = 0;
        string? inner = null;
        first.Changed += (_, _) =>
        {
            calls++;
            if (calls != 1)
            {
                return;
            }

            inner = Capture(() => owner.Freeze());
        };
        var outer = Capture(() => owner.Freeze());
        var actual = $"outer:{outer}|inner:{inner}|calls:{calls}|owner:{owner.IsFrozen}|first:{first.IsFrozen}|second:{second.IsFrozen}";
        await Assert.That(actual).IsEqualTo("outer:ok|inner:ok|calls:1|owner:True|first:True|second:True");
    }

    /// <summary>Checks the observed native behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildChangedCrossThreadReads()
    {
        var first = new Node();
        var second = new Node();
        var owner = new Node { First = first, Second = second };
        string? observed = null;
        first.Changed += (_, _) =>
        {
            var thread = new Thread(() => observed = $"first:{Capture(() => _ = first.GetValue(Node.NumberProperty))}|" +
                $"second:{Capture(() => _ = second.GetValue(Node.NumberProperty))}|owner:{Capture(() => _ = owner.GetValue(Node.NumberProperty))}");
            thread.Start();
            thread.Join();
        };
        owner.Freeze();
        await Assert.That(observed).IsEqualTo("first:ok|second:InvalidOperationException|owner:InvalidOperationException");
    }

    /// <summary>Reports completion or exception type.</summary>
    /// <param name="action">The action to run.</param>
    /// <returns>The outcome.</returns>
    private static string Capture(Action action)
    {
        try
        {
            action();
            return "ok";
        }
        catch (Exception exception)
        {
            return exception.GetType().Name;
        }
    }

    /// <summary>A pair of dependency property children.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>The first child property.</summary>
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.Register(nameof(First), typeof(Node), typeof(Node));

        /// <summary>The second child property.</summary>
        internal static readonly DependencyProperty SecondProperty = DependencyProperty.Register(nameof(Second), typeof(Node), typeof(Node));

        /// <summary>The cross-thread read property.</summary>
        internal static readonly DependencyProperty NumberProperty = DependencyProperty.Register("Number", typeof(int), typeof(Node));

        /// <summary>Gets or sets the first child.</summary>
        internal Node? First { get => (Node?)GetValue(FirstProperty); set => SetValue(FirstProperty, value); }

        /// <summary>Gets or sets the second child.</summary>
        internal Node? Second { get => (Node?)GetValue(SecondProperty); set => SetValue(SecondProperty, value); }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();
    }
}
