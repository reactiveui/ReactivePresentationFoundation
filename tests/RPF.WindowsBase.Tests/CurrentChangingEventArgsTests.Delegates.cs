// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises real typed delegate publication.</summary>
public sealed partial class CurrentChangingEventArgsTests
{
    /// <summary>The first multicast entry.</summary>
    private const int FirstHandler = 1;

    /// <summary>The failing multicast entry.</summary>
    private const int SecondHandler = 2;

    /// <summary>The unreachable entry after the original exception.</summary>
    private const int ThirdHandler = 3;

    /// <summary>The exact observed prefix before multicast dispatch propagates an error.</summary>
    private static readonly int[] ExpectedFailureOrder = [FirstHandler, SecondHandler];

    /// <summary>The typed delegate passes the original sender and mutable event to a consumer.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task DelegatePreservesSenderAndEventIdentity()
    {
        var publisher = new EventSource();
        var value = new CurrentChangingEventArgs();
        var observed = false;
        publisher.CurrentChanging += (sender, e) =>
        {
            observed = ReferenceEquals(sender, publisher) && ReferenceEquals(e, value);
            e.Cancel = true;
        };
        publisher.Publish(value);
        Require(observed && value.Cancel, "The handler receives and changes the original event instance.");
        return Task.CompletedTask;
    }

    /// <summary>The canonical oblivious delegate signature accepts null boundary values.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Style", "SST2228", Justification = "The canonical typed delegate invocation, including null boundary values, is the contract under test.")]
    public Task DelegateAcceptsNullSenderAndArguments()
    {
        object? sender = null;
        CurrentChangingEventArgs? args = null;
        var observed = false;
        CurrentChangingEventHandler handler = (actualSender, e) => observed = actualSender is null && e is null;
        handler(sender: sender, e: args);
        Require(observed, "The delegate forwards null values without an invented guard.");
        return Task.CompletedTask;
    }

    /// <summary>Multicast dispatch retains prior cancellation and propagates the original failure.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task MulticastStopsAtOriginalFailure()
    {
        var value = new CurrentChangingEventArgs();
        var publisher = new EventSource();
        var original = new InvalidOperationException("handler failure");
        var order = new List<int>();
        publisher.CurrentChanging += (_, e) =>
        {
            order.Add(FirstHandler);
            e.Cancel = true;
        };
        publisher.CurrentChanging += (_, _) =>
        {
            order.Add(SecondHandler);
            throw original;
        };
        publisher.CurrentChanging += (_, _) => order.Add(ThirdHandler);
        Exception? observed = null;
        try
        {
            publisher.Publish(value);
        }
        catch (Exception error)
        {
            observed = error;
        }

        Require(ReferenceEquals(observed, original), "Normal event publication must preserve the original handler exception.");
        Require(order.SequenceEqual(ExpectedFailureOrder) && value.Cancel, "Later handlers do not run, and prior cancellation remains accepted.");
        return Task.CompletedTask;
    }

    /// <summary>A real test publisher uses the canonical event delegate.</summary>
    private sealed class EventSource
    {
        /// <summary>Publishes a prospective current change.</summary>
        [SuppressMessage("Style", "SST2304", Justification = "This publisher exercises the canonical WPF CurrentChangingEventHandler contract.")]
        [SuppressMessage("Design", "RCS1159", Justification = "This publisher exercises the canonical WPF CurrentChangingEventHandler contract.")]
        public event CurrentChangingEventHandler? CurrentChanging;

        /// <summary>Invokes the real delegate with this publisher and the supplied event.</summary>
        /// <param name="args">The event passed to each handler.</param>
        public void Publish(CurrentChangingEventArgs args) => CurrentChanging?.Invoke(this, args);
    }
}
