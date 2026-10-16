// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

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
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelegatePreservesSenderAndEventIdentity()
    {
        List<(bool Condition, string Message)> observations = [];
        var publisher = new EventSource();
        var value = new CurrentChangingEventArgs();
        var observed = false;
        publisher.CurrentChanging += (sender, e) =>
        {
            observed = ReferenceEquals(sender, publisher) && ReferenceEquals(e, value);
            e.Cancel = true;
        };
        publisher.Publish(value);
        observations.Add((observed && value.Cancel, "The handler receives and changes the original event instance."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>The canonical oblivious delegate signature accepts null boundary values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DelegateAcceptsNullSenderAndArguments()
    {
        List<(bool Condition, string Message)> observations = [];
        object? sender = null;
        CurrentChangingEventArgs? args = null;
        var observed = false;
        CurrentChangingEventHandler handler = (actualSender, e) => observed = actualSender is null && e is null;
        InvokeCanonicalHandler(handler, sender, args);
        observations.Add((observed, "The delegate forwards null values without an invented guard."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Multicast dispatch retains prior cancellation and propagates the original failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MulticastStopsAtOriginalFailure()
    {
        List<(bool Condition, string Message)> observations = [];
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

        observations.Add((ReferenceEquals(observed, original), "Normal event publication must preserve the original handler exception."));
        observations.Add((order.SequenceEqual(ExpectedFailureOrder) && value.Cancel, "Later handlers do not run, and prior cancellation remains accepted."));
        foreach (var assertion in observations)
        {
            await Assert.That(assertion.Condition).IsTrue().Because(assertion.Message);
        }
    }

    /// <summary>Invokes the exact delegate contract across a typed consumer boundary.</summary>
    /// <param name="handler">The canonical event delegate.</param>
    /// <param name="sender">The sender, including a null boundary value.</param>
    /// <param name="args">The event, including a null boundary value.</param>
    private static void InvokeCanonicalHandler(CurrentChangingEventHandler handler, object? sender, CurrentChangingEventArgs? args) => handler(sender, args);
}
