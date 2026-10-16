// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises cancellation primitives independently of collection-view implementation.</summary>
public sealed partial class CurrentChangingEventArgsTests
{
    /// <summary>A default event permits cancellation and starts uncanceled.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DefaultConstructorPermitsCancellation()
    {
        var value = new CurrentChangingEventArgs();
        Require(value.IsCancelable && !value.Cancel, "Default events are cancelable and initially uncanceled.");
        value.Cancel = true;
        Require(value.Cancel, "A default event accepts cancellation.");
        return Task.CompletedTask;
    }

    /// <summary>The explicit constructor preserves either requested capability.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ExplicitConstructorRetainsCapability()
    {
        var enabled = new CurrentChangingEventArgs(isCancelable: true);
        var disabled = new CurrentChangingEventArgs(isCancelable: false);
        Require(enabled.IsCancelable && !disabled.IsCancelable, "The named constructor argument determines cancellation capability.");
        Require(!enabled.Cancel && !disabled.Cancel, "Both constructor variants start uncanceled.");
        return Task.CompletedTask;
    }

    /// <summary>A cancelable event retains changes in either direction without altering capability.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task CancellationCanBeClearedAndRequestedAgain()
    {
        var value = new CurrentChangingEventArgs(true);
        value.Cancel = true;
        Require(value.Cancel && value.IsCancelable, "The first cancellation is retained.");
        value.Cancel = false;
        Require(!value.Cancel && value.IsCancelable, "Clearing cancellation preserves the capability.");
        value.Cancel = true;
        Require(value.Cancel && value.IsCancelable, "The same event can be canceled again.");
        return Task.CompletedTask;
    }

    /// <summary>A rejected cancellation cannot modify the event state.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NonCancelableCancellationThrowsBeforeMutation()
    {
        var value = new CurrentChangingEventArgs(false);
        var rejected = false;
        try
        {
            value.Cancel = true;
        }
        catch (InvalidOperationException)
        {
            rejected = true;
        }

        Require(rejected, "Requesting cancellation on a noncancelable event must throw.");
        Require(!value.Cancel && !value.IsCancelable, "Rejected cancellation leaves both states intact.");
        return Task.CompletedTask;
    }

    /// <summary>The explicit portable policy accepts a false write on a noncancelable event.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task NonCancelableFalseWriteRetainsPortablePolicy()
    {
        var value = new CurrentChangingEventArgs(false);
        value.Cancel = false;
        Require(!value.Cancel && !value.IsCancelable, "Writing false is not a cancellation request under the documented RPF policy.");
        return Task.CompletedTask;
    }

    /// <summary>Applications can derive from either canonical public constructor.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task ApplicationDerivedArgumentsRetainBaseBehavior()
    {
        var ordinary = new DerivedArguments();
        var explicitValue = new DerivedArguments(false);
        ordinary.Cancel = true;
        Require(ordinary.Cancel && ordinary.IsCancelable, "A derived default event retains base cancellation behavior.");
        Require(!explicitValue.Cancel && !explicitValue.IsCancelable, "A derived bool constructor retains the requested capability.");
        return Task.CompletedTask;
    }

    /// <summary>Asserts an event contract invariant.</summary>
    /// <param name="condition">Whether the invariant holds.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Uses the canonical extension surface as an ordinary application would.</summary>
    private sealed class DerivedArguments : CurrentChangingEventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="DerivedArguments"/> class with the public default base constructor.</summary>
        public DerivedArguments()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="DerivedArguments"/> class with the explicit base capability.</summary>
        /// <param name="isCancelable">Whether cancellation is permitted.</param>
        public DerivedArguments(bool isCancelable)
            : base(isCancelable)
        {
        }
    }
}
