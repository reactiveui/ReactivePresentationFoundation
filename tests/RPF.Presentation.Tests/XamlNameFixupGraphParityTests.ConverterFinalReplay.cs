// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks final non-direct property replay against pinned WPF source.</summary>
/// <remarks>
/// CompleteNameReferences processes remaining non-direct reparses even when their optional
/// name remains unresolved. The test converter deliberately accepts a null resolution on
/// final replay. Expectations derive from dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d; these are not native runtime receipts.
/// </remarks>
public sealed partial class XamlNameFixupGraphParityTests
{
    /// <summary>Final conversion retry shares access state while preserving the saved context.</summary>
    /// <param name="mode">The replay failure or retry mode.</param>
    /// <param name="sticky">Whether the replay records access denial.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(ReplayDescriptorAccess, true)]
    [Arguments(ReplayDescriptorMissing, false)]
    [Arguments(ReplayCallbackAccess, true)]
    public async Task FinalPropertyReplayRetryControlsLaterFactory(int mode, bool sticky)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateReplayAccessSettings();
        var state = new ReplayConverterState(mode);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var input = StartStickyPropertyReplay(writer, schema, state);
            await AssertFinalReplayPending(state);
            writer.SetLineInfo(ReplayLaterLine, ReplayLaterColumn);
            writer.WriteEndObject();
            await AssertStickyReplayResult(writer, state, input, null, mode);
            await AssertFinalReplayResolver(state);
            writer.Clear();
            await AssertStickyReplayFactory(writer, schema, sticky);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Final replay preserves a noncritical exception and saved value coordinates.</summary>
    /// <param name="wrapped">Whether the failure is wrapped in a target invocation exception.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FinalPropertyReplayFailureUsesSavedLineInfo(bool wrapped)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateReplayAccessSettings();
        var state = new ReplayConverterState(wrapped ? ReplayDescriptorWrappedOther : ReplayDescriptorOther);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var input = StartStickyPropertyReplay(writer, schema, state);
            await AssertFinalReplayPending(state);
            writer.SetLineInfo(ReplayLaterLine, ReplayLaterColumn);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.ReplayFailure);
            await Assert.That(exception.LineNumber).IsEqualTo(ReplayValueLine);
            await Assert.That(exception.LinePosition).IsEqualTo(ReplayValueColumn);
            await AssertFailedStickyReplay(state, input);
            writer.Clear();
            await AssertStickyReplayFactory(writer, schema, sticky: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Final replay propagates direct and wrapped security exceptions without retry.</summary>
    /// <param name="wrapped">Whether the security exception is wrapped.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FinalPropertyReplaySecurityFailureIsNotRetried(bool wrapped)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateReplayAccessSettings();
        var state = new ReplayConverterState(wrapped ? ReplayDescriptorWrappedSecurity : ReplayDescriptorSecurity);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var input = StartStickyPropertyReplay(writer, schema, state);
            await AssertFinalReplayPending(state);
            if (wrapped)
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<TargetInvocationException>();
                await Assert.That(exception).IsSameReferenceAs(state.ReplayFailure);
            }
            else
            {
                var exception = await Assert.That(() => writer.WriteEndObject()).Throws<SecurityException>();
                await Assert.That(exception).IsSameReferenceAs(state.ReplayFailure);
            }

            await AssertFailedStickyReplay(state, input);
            writer.Clear();
            await AssertStickyReplayFactory(writer, schema, sticky: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks that the initial conversion is still waiting before root completion.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFinalReplayPending(ReplayConverterState state)
    {
        await Assert.That(state.DescriptorCalls).IsEqualTo(ReplayInitialDescriptorRequests);
        await Assert.That(state.ConvertCalls).IsEqualTo(1);
        await Assert.That(state.HandlerCalls).IsEqualTo(1);
        await Assert.That(state.SetterCalls).IsEqualTo(0);
        await Assert.That(state.InitialContext).IsNotNull();
        var resolver = (IXamlNameResolver)state.InitialContext!.GetService(typeof(IXamlNameResolver))!;
        await Assert.That(resolver.IsFixupTokenAvailable).IsTrue();
        await Assert.That(resolver.Resolve(RequestedName)).IsNull();
    }

    /// <summary>Checks that the saved replay context is in final name resolution.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFinalReplayResolver(ReplayConverterState state)
    {
        await Assert.That(state.ReplayContext).IsNotNull();
        var resolver = (IXamlNameResolver)state.ReplayContext!.GetService(typeof(IXamlNameResolver))!;
        await Assert.That(resolver.IsFixupTokenAvailable).IsFalse();
        await Assert.That(resolver.Resolve(RequestedName)).IsNull();
    }
}
