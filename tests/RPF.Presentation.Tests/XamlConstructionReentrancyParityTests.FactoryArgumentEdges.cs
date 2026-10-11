// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks reference argument and exception boundaries in elevated factories.</summary>
/// <remarks>
/// Source-derived from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d:
/// DynamicMethodRuntime.InvokeFactoryMethod binds all static members before creating
/// its access-limited delegate; its delegate casts arguments in positional order.
/// PartialTrustTolerantRuntime retries MissingMethodException, and
/// ClrObjectRuntime.CreateWithFactoryMethod unwraps one TargetInvocationException.
/// These tests are source-derived expectations, not native WPF runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Both original reference slots retain their order and identity, including null.</summary>
    /// <param name="nullFirst">Whether the first argument is null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ElevatedFactoryPreservesTwoReferenceArgumentSlots(bool nullFirst)
    {
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var marker = new object();
            object? first = nullFirst ? null : marker;
            object? second = nullFirst ? marker : null;
            StartArgumentEdgeFactory(writer, nameof(ArgumentEdgeFactoryRoot.CreatePair), first, second);
            writer.WriteEndObject();
            await Assert.That(writer.Result).IsTypeOf<ArgumentEdgeFactoryRoot>();
            var result = (ArgumentEdgeFactoryRoot)writer.Result!;
            await Assert.That(result.First).IsSameReferenceAs(first);
            await Assert.That(result.Second).IsSameReferenceAs(second);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Binding selects the private string overload before assembly access is checked.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryRejectsSelectedPrivateOverloadBeforeAnyCallback()
    {
        using var state = ArgumentEdgeState.Activate();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartArgumentEdgeFactory(writer, nameof(ArgumentEdgeFactoryRoot.CreateCompeting), "specific");
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.Calls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A retry with an argument unwraps the outer explicit invocation wrapper exactly once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedArgumentFactoryRetryPreservesNestedInvocationWrapper()
    {
        using var state = ArgumentEdgeState.Activate();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var argument = new object();
            StartArgumentEdgeFactory(writer, nameof(ArgumentEdgeFactoryRoot.CreateRetry), argument);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(state.Calls).IsEqualTo(BothInvokerAttempts);
            await Assert.That(state.LastArgument).IsSameReferenceAs(argument);
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.InnerWrapper);
            await Assert.That(state.InnerWrapper.InnerException).IsSameReferenceAs(state.KnownInner);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes original positional factory arguments without completing construction.</summary>
    /// <param name="writer">The configured writer.</param>
    /// <param name="method">The selected factory name.</param>
    /// <param name="arguments">The original argument slots.</param>
    private static void StartArgumentEdgeFactory(XamlObjectWriter writer, string method, params object?[] arguments)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(ArgumentEdgeFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        foreach (var argument in arguments)
        {
            writer.WriteValue(argument);
        }

        writer.WriteEndMember();
    }

    /// <summary>A public owner with fixed reference overloads and a retrying callback.</summary>
    public sealed class ArgumentEdgeFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="ArgumentEdgeFactoryRoot"/> class.</summary>
        /// <param name="first">The first original slot.</param>
        /// <param name="second">The second original slot.</param>
        private ArgumentEdgeFactoryRoot(object? first, object? second)
        {
            First = first;
            Second = second;
        }

        /// <summary>Gets the first original argument.</summary>
        public object? First { get; }

        /// <summary>Gets the second original argument.</summary>
        public object? Second { get; }

        /// <summary>Provides a public candidate that cannot bind two arguments.</summary>
        /// <returns>The public marker.</returns>
        public static ArgumentEdgeFactoryRoot CreatePair() => new(null, null);

        /// <summary>Provides an inapplicable public candidate and preserves the private overload.</summary>
        /// <returns>The public marker.</returns>
        public static ArgumentEdgeFactoryRoot CreateCompeting()
        {
            _ = (Func<string, ArgumentEdgeFactoryRoot>)CreateCompeting;
            ArgumentEdgeState.Current!.Calls++;
            return CreatePair();
        }

        /// <summary>Requests retry, then throws two explicit invocation wrappers.</summary>
        /// <param name="argument">The original reference.</param>
        /// <returns>The factory result, which this callback never produces.</returns>
        public static ArgumentEdgeFactoryRoot CreateRetry(object argument)
        {
            var state = ArgumentEdgeState.Current!;
            state.Calls++;
            state.LastArgument = argument;
            throw state.Calls == 1 ? state.FirstFailure : state.OuterWrapper;
        }

        /// <summary>Receives both original argument slots under assembly access.</summary>
        /// <param name="first">The first slot.</param>
        /// <param name="second">The second slot.</param>
        /// <returns>The original slots.</returns>
        internal static ArgumentEdgeFactoryRoot CreatePair(object? first, object? second) => new(first, second);

        /// <summary>Records an incorrect choice of the less specific authorized overload.</summary>
        /// <param name="argument">The less specific argument.</param>
        /// <returns>The original argument.</returns>
        internal static ArgumentEdgeFactoryRoot CreateCompeting(object argument)
        {
            ArgumentEdgeState.Current!.Calls++;
            return new(argument, null);
        }

        /// <summary>Records any invocation before the required private access check.</summary>
        /// <param name="argument">The more specific argument.</param>
        /// <returns>The original argument.</returns>
        private static ArgumentEdgeFactoryRoot CreateCompeting(string argument)
        {
            ArgumentEdgeState.Current!.Calls++;
            return new(argument, null);
        }
    }

    /// <summary>Isolates callback counts, references, and exception identities per asynchronous flow.</summary>
    private sealed class ArgumentEdgeState : IDisposable
    {
        /// <summary>The active asynchronous scope.</summary>
        private static readonly AsyncLocal<ArgumentEdgeState?> Active = new();

        /// <summary>The preceding scope.</summary>
        private readonly ArgumentEdgeState? _previous;

        /// <summary>Initializes a new instance of the <see cref="ArgumentEdgeState"/> class.</summary>
        private ArgumentEdgeState()
        {
            _previous = Active.Value;
            InnerWrapper = new(KnownInner);
            OuterWrapper = new(InnerWrapper);
        }

        /// <summary>Gets the active state.</summary>
        public static ArgumentEdgeState? Current => Active.Value;

        /// <summary>Gets the transparent callback failure requesting retry.</summary>
        public MissingMethodException FirstFailure { get; } = new("transparent argument callback");

        /// <summary>Gets the innermost callback failure.</summary>
        public InvalidOperationException KnownInner { get; } = new("elevated argument callback");

        /// <summary>Gets the explicit wrapper preserved by one-level unwrapping.</summary>
        public TargetInvocationException InnerWrapper { get; }

        /// <summary>Gets the explicit wrapper removed by one-level unwrapping.</summary>
        public TargetInvocationException OuterWrapper { get; }

        /// <summary>Gets or sets the number of callback side effects.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the last original reference.</summary>
        public object? LastArgument { get; set; }

        /// <summary>Activates state synchronously in the caller execution context.</summary>
        /// <returns>The state restoring the preceding scope on disposal.</returns>
        public static ArgumentEdgeState Activate()
        {
            ArgumentEdgeState state = new();
            Active.Value = state;
            return state;
        }

        /// <inheritdoc/>
        public void Dispose() => Active.Value = _previous;
    }
}
