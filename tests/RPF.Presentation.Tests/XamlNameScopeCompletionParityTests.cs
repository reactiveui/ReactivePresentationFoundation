// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks name-scope completion against pinned WPF source, without claiming native runtime validation.</summary>
/// <remarks>
/// The oracle is dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d,
/// ObjectWriterContext.cs (subscriber list and StackWalkNameResolver) and ServiceProviderContext.cs
/// (event forwarding), together with validation/COHORTS.md (cohort XamlMarkupReceiverParityV1172); license: third-party/dotnet-wpf/LICENSE.TXT.
/// </remarks>
public sealed partial class XamlNameScopeCompletionParityTests
{
    /// <summary>The first root registration retained across Clear.</summary>
    private const string FirstRootName = "first";

    /// <summary>The second root registration used after Clear.</summary>
    private const string SecondRootName = "second";

    /// <summary>The third root registration used after removing handlers.</summary>
    private const string ThirdRootName = "third";

    /// <summary>The deliberately unresolved forward-reference name.</summary>
    private const string MissingName = "missing";

    /// <summary>The exception text from the deliberately failing callback.</summary>
    private const string CallbackFailureMessage = "completion subscriber";

    /// <summary>The number of subscribers in each successful notification wave.</summary>
    private const int SubscribersPerWave = 2;

    /// <summary>The number of callback observations after two waves.</summary>
    private const int TwoWaveObservations = 4;

    /// <summary>Subscriptions are globally ordered; every callback gets its own resolver and shares the wave arguments.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletionPreservesGlobalSubscriptionOrderAndAllocatesWaveArguments()
    {
        using var writer = new XamlObjectWriter(new());
        var first = StartRoot(writer, FirstRootName);
        var observations = new List<(string Label, object? Sender, EventArgs Args)>();
        first.Second!.OnNameScopeInitializationComplete += (sender, args) => observations.Add((SecondRootName, sender, args));
        first.First!.OnNameScopeInitializationComplete += (sender, args) => observations.Add((FirstRootName, sender, args));
        writer.WriteEndObject();

        await Assert.That(observations.Count).IsEqualTo(SubscribersPerWave);
        await Assert.That($"{observations[0].Label},{observations[1].Label}").IsEqualTo("second,first");
        await Assert.That(observations[0].Sender).IsNotSameReferenceAs(first.Second);
        await Assert.That(observations[1].Sender).IsNotSameReferenceAs(first.First);
        await Assert.That(observations[0].Sender).IsNotSameReferenceAs(observations[1].Sender);
        await Assert.That(observations[0].Args).IsSameReferenceAs(observations[1].Args);
        await Assert.That(observations[0].Args).IsNotSameReferenceAs(EventArgs.Empty);

        writer.Clear();
        _ = StartRoot(writer, SecondRootName);
        writer.WriteEndObject();
        await Assert.That(observations.Count).IsEqualTo(TwoWaveObservations);
        await Assert.That($"{observations[0].Label},{observations[1].Label},{observations[SubscribersPerWave].Label},{observations[^1].Label}").IsEqualTo("second,first,second,first");
        await Assert.That(observations[SubscribersPerWave].Sender).IsNotSameReferenceAs(observations[0].Sender);
        await Assert.That(observations[SubscribersPerWave].Args).IsNotSameReferenceAs(observations[0].Args);
        await Assert.That(observations[^1].Args).IsSameReferenceAs(observations[SubscribersPerWave].Args);
        await Assert.That(((IXamlNameResolver)observations[^1].Sender!).Resolve(FirstRootName)).IsSameReferenceAs(first);
        await Assert.That(((IXamlNameResolver)observations[^1].Sender!).Resolve(SecondRootName)).IsNull();
    }

    /// <summary>Removing an equal handler through another provider removes its first record, including across Clear.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingDuplicateThroughNewProviderRemovesFirstCapturedScope()
    {
        using var writer = new XamlObjectWriter(new());
        var first = StartRoot(writer, FirstRootName);
        var senders = new List<IXamlNameResolver>();
        EventHandler handler = (sender, _) => senders.Add((IXamlNameResolver)sender!);
        first.First!.OnNameScopeInitializationComplete += handler;
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(1);
        await Assert.That(senders[0].Resolve(FirstRootName)).IsSameReferenceAs(first);

        writer.Clear();
        var second = StartRoot(writer, SecondRootName);
        second.First!.OnNameScopeInitializationComplete += handler;
        second.Second!.OnNameScopeInitializationComplete -= handler;
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(SubscribersPerWave);
        await Assert.That(senders[^1].Resolve(FirstRootName)).IsNull();
        await Assert.That(senders[^1].Resolve(SecondRootName)).IsSameReferenceAs(second);

        writer.Clear();
        var third = StartRoot(writer, ThirdRootName);
        third.First!.OnNameScopeInitializationComplete -= handler;
        third.Second!.OnNameScopeInitializationComplete -= handler;
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(SubscribersPerWave);
    }

    /// <summary>Repeated equal subscriptions remain distinct records until each is explicitly removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateSubscriptionsRemainAfterEachSuccessfulRoot()
    {
        using var writer = new XamlObjectWriter(new());
        var root = StartRoot(writer, FirstRootName);
        var senders = new List<object?>();
        EventHandler handler = (sender, _) => senders.Add(sender);
        root.First!.OnNameScopeInitializationComplete += handler;
        root.Second!.OnNameScopeInitializationComplete += handler;
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(SubscribersPerWave);
        await Assert.That(senders[0]).IsNotSameReferenceAs(senders[1]);

        writer.Clear();
        _ = StartRoot(writer, SecondRootName);
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(TwoWaveObservations);
        root.Second!.OnNameScopeInitializationComplete -= handler;
        writer.Clear();
        _ = StartRoot(writer, ThirdRootName);
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(TwoWaveObservations + 1);
    }

    /// <summary>The completion sender remains a completed resolver even while the writer constructs another root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletedResolverHasTerminalFixupAndNoOpEventServices()
    {
        using var writer = new XamlObjectWriter(new());
        var first = StartRoot(writer, FirstRootName);
        var senders = new List<IXamlNameResolver>();
        EventHandler original = (sender, _) => senders.Add((IXamlNameResolver)sender!);
        first.First!.OnNameScopeInitializationComplete += original;
        writer.WriteEndObject();
        var completed = senders[0];
        var unexpected = 0;
        EventHandler late = (_, _) => unexpected++;
        completed.OnNameScopeInitializationComplete += late;
        completed.OnNameScopeInitializationComplete -= original;

        writer.Clear();
        _ = StartRoot(writer, SecondRootName);
        await Assert.That(completed.IsFixupTokenAvailable).IsFalse();
        await Assert.That(completed.GetFixupToken([MissingName])).IsNull();
        await Assert.That(completed.GetFixupToken([MissingName], true)).IsNull();
        await Assert.That(completed.GetFixupToken([FirstRootName, MissingName], false)).IsNull();
        await Assert.That(completed.GetFixupToken(null!)).IsNull();
        await Assert.That(completed.GetFixupToken(null!, true)).IsNull();
        await Assert.That(completed.Resolve(FirstRootName, out var initialized)).IsSameReferenceAs(first);
        await Assert.That(initialized).IsTrue();
        await Assert.That(completed.Resolve(MissingName, out initialized)).IsNull();
        await Assert.That(initialized).IsFalse();
        KeyValuePair<string, object>[] names = [.. completed.GetAllNamesAndValuesInScope()];
        await Assert.That(names.Length).IsEqualTo(1);
        await Assert.That(names[0].Key).IsEqualTo(FirstRootName);
        await Assert.That(names[0].Value).IsSameReferenceAs(first);
        writer.WriteEndObject();
        completed.OnNameScopeInitializationComplete -= late;
        await Assert.That(unexpected).IsEqualTo(0);
        await Assert.That(senders.Count).IsEqualTo(SubscribersPerWave);
        await Assert.That(senders[^1]).IsNotSameReferenceAs(completed);
    }

    /// <summary>A throwing subscriber stops that wave and remains registered for a later successful root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingSubscriberAbortsWaveAndRemainsRegistered()
    {
        using var writer = new XamlObjectWriter(new());
        var root = StartRoot(writer, FirstRootName);
        var calls = new List<string>();
        var shouldThrow = true;
        root.First!.OnNameScopeInitializationComplete += (_, _) =>
        {
            calls.Add(FirstRootName);
            if (!shouldThrow)
            {
                return;
            }

            throw new InvalidOperationException(CallbackFailureMessage);
        };
        root.Second!.OnNameScopeInitializationComplete += (_, _) => calls.Add(SecondRootName);
        var exception = await Assert.That(() => writer.WriteEndObject()).Throws<InvalidOperationException>();
        await Assert.That(exception!.Message).IsEqualTo(CallbackFailureMessage);
        await Assert.That(string.Join(",", calls)).IsEqualTo(FirstRootName);
        shouldThrow = false;
        writer.Clear();
        _ = StartRoot(writer, SecondRootName);
        writer.WriteEndObject();
        await Assert.That(string.Join(",", calls)).IsEqualTo("first,first,second");
    }

    /// <summary>Adding or removing a live subscription during notification invalidates the subscriber iteration.</summary>
    /// <param name="remove">Whether the callback removes the following subscriber instead of adding one.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MutatingLiveSubscriptionsDuringCompletionInvalidatesIteration(bool remove)
    {
        using var writer = new XamlObjectWriter(new());
        var root = StartRoot(writer, FirstRootName);
        var followingCalls = 0;
        EventHandler following = (_, _) => followingCalls++;
        root.First!.OnNameScopeInitializationComplete += (_, _) =>
        {
            if (remove)
            {
                root.Second!.OnNameScopeInitializationComplete -= following;
            }
            else
            {
                root.Second!.OnNameScopeInitializationComplete += following;
            }
        };
        root.Second!.OnNameScopeInitializationComplete += following;
        await Assert.That(() => writer.WriteEndObject()).Throws<InvalidOperationException>();
        await Assert.That(followingCalls).IsEqualTo(0);
    }

    /// <summary>Disposal closes an unfinished root without sending completion, even with unresolved references.</summary>
    /// <param name="unresolved">Whether the root contains an unresolved forward reference.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisposalDoesNotNotifyIncompleteRootSubscribers(bool unresolved)
    {
        using var writer = new XamlObjectWriter(new());
        var root = StartRoot(writer, FirstRootName);
        var notifications = 0;
        root.First!.OnNameScopeInitializationComplete += (_, _) => notifications++;
        if (unresolved)
        {
            WriteMissingReference(writer);
        }

        ((IDisposable)writer).Dispose();
        await Assert.That(notifications).IsEqualTo(0);
        await Assert.That(() => writer.WriteEndObject()).Throws<ObjectDisposedException>();
    }

    /// <summary>A failed final fixup and subsequent Clear do not send completion notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReferenceCompletionAndClearDoNotNotify()
    {
        using var writer = new XamlObjectWriter(new());
        var root = StartRoot(writer, FirstRootName);
        var senders = new List<IXamlNameResolver>();
        root.First!.OnNameScopeInitializationComplete += (sender, _) => senders.Add((IXamlNameResolver)sender!);
        WriteMissingReference(writer);
        await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
        await Assert.That(senders.Count).IsEqualTo(0);
        writer.Clear();
        await Assert.That(senders.Count).IsEqualTo(0);
    }

    /// <summary>Adding through a retained provider captures the scopes active at the time of subscription.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedProviderCapturesNewRootScopeWhenHandlerIsAddedAfterClear()
    {
        using var writer = new XamlObjectWriter(new());
        var first = StartRoot(writer, FirstRootName);
        writer.WriteEndObject();
        writer.Clear();
        var second = StartRoot(writer, SecondRootName);
        IXamlNameResolver? completed = null;
        first.First!.OnNameScopeInitializationComplete += (sender, _) => completed = (IXamlNameResolver)sender!;
        writer.WriteEndObject();
        await Assert.That(completed!.Resolve(FirstRootName)).IsNull();
        await Assert.That(completed.Resolve(SecondRootName)).IsSameReferenceAs(second);
    }

    /// <summary>Disposing a completed writer does not send a second completion notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposalDoesNotRepeatAnAlreadySuccessfulCompletion()
    {
        using var writer = new XamlObjectWriter(new());
        var root = StartRoot(writer, FirstRootName);
        var notifications = 0;
        root.First!.OnNameScopeInitializationComplete += (_, _) => notifications++;
        writer.WriteEndObject();
        await Assert.That(notifications).IsEqualTo(1);
        ((IDisposable)writer).Dispose();
        await Assert.That(notifications).IsEqualTo(1);
    }
}
