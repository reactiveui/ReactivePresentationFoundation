// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises cancellation primitives independently of collection-view implementation.</summary>
public sealed partial class CurrentChangingEventArgsTests
{
    /// <summary>A default event permits cancellation and starts uncanceled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultConstructorPermitsCancellation()
    {
        List<(bool Condition, string Message)> observations = [];
        var value = new CurrentChangingEventArgs();
        observations.Add((value.IsCancelable && !value.Cancel, "Default events are cancelable and initially uncanceled."));
        value.Cancel = true;
        observations.Add((value.Cancel, "A default event accepts cancellation."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>The explicit constructor preserves either requested capability.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitConstructorRetainsCapability()
    {
        List<(bool Condition, string Message)> observations = [];
        var enabled = new CurrentChangingEventArgs(isCancelable: true);
        var disabled = new CurrentChangingEventArgs(isCancelable: false);
        observations.Add((enabled.IsCancelable && !disabled.IsCancelable, "The named constructor argument determines cancellation capability."));
        observations.Add((!enabled.Cancel && !disabled.Cancel, "Both constructor variants start uncanceled."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>A cancelable event retains changes in either direction without altering capability.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CancellationCanBeClearedAndRequestedAgain()
    {
        List<(bool Condition, string Message)> observations = [];
        var value = new CurrentChangingEventArgs(true);
        value.Cancel = true;
        observations.Add((value.Cancel && value.IsCancelable, "The first cancellation is retained."));
        value.Cancel = false;
        observations.Add((!value.Cancel && value.IsCancelable, "Clearing cancellation preserves the capability."));
        value.Cancel = true;
        observations.Add((value.Cancel && value.IsCancelable, "The same event can be canceled again."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>A rejected cancellation cannot modify the event state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NonCancelableCancellationThrowsBeforeMutation()
    {
        List<(bool Condition, string Message)> observations = [];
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

        observations.Add((rejected, "Requesting cancellation on a noncancelable event must throw."));
        observations.Add((!value.Cancel && !value.IsCancelable, "Rejected cancellation leaves both states intact."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>The explicit portable policy accepts a false write on a noncancelable event.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NonCancelableFalseWriteRetainsPortablePolicy()
    {
        List<(bool Condition, string Message)> observations = [];
        var value = new CurrentChangingEventArgs(false);
        value.Cancel = false;
        observations.Add((!value.Cancel && !value.IsCancelable, "Writing false is not a cancellation request under the documented RPF policy."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Applications can derive from either canonical public constructor.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ApplicationDerivedArgumentsRetainBaseBehavior()
    {
        List<(bool Condition, string Message)> observations = [];
        var ordinary = new DerivedArguments();
        var explicitValue = new DerivedArguments(false);
        ordinary.Cancel = true;
        observations.Add((ordinary.Cancel && ordinary.IsCancelable, "A derived default event retains base cancellation behavior."));
        observations.Add((!explicitValue.Cancel && !explicitValue.IsCancelable, "A derived bool constructor retains the requested capability."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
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
