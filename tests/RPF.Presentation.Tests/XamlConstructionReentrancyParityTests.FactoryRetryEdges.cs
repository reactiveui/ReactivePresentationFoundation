// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks zero-argument factory fallback and exception identity boundaries.</summary>
/// <remarks>
/// Expectations derive from ClrObjectRuntime.CreateWithFactoryMethod and
/// PartialTrustTolerantRuntime.CreateWithFactoryMethod at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Omitted x:Arguments supplies null
/// arguments. The transparent runtime unwraps MissingMethodException before fallback;
/// an explicit invocation wrapper from the elevated callback is unwrapped by the writer.
/// These are source-derived checks, not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Omitted arguments retain the callback retry and its access requirement.</summary>
    /// <param name="access">Whether elevated invocation is available.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PublicFactoryWithOmittedArgumentsRetriesOnlyWithAccess(bool access)
    {
        using var state = FactoryRetryState.Activate(FactoryMissingMethodFailure);
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, access ? AssemblyFactoryAccess : NoFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartOmittedArgumentsFactory(writer, typeof(RetryFactoryRoot), nameof(RetryFactoryRoot.Create));
            if (access)
            {
                writer.WriteEndObject();
                await Assert.That(state.Calls).IsEqualTo(BothInvokerAttempts);
                await Assert.That(state.Result).IsNotNull();
                await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(state.Calls).IsEqualTo(1);
            await Assert.That(state.Result).IsNull();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>The elevated callback's explicit invocation wrapper is unwrapped once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ElevatedFactoryRetryUnwrapsTargetInvocationExceptionOnce()
    {
        using var state = FactoryRetryEdgeState.Activate();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartOmittedArgumentsFactory(writer, typeof(RetryEdgeFactoryRoot), nameof(RetryEdgeFactoryRoot.Create));
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(state.Calls).IsEqualTo(BothInvokerAttempts);
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.KnownInner);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the factory directive while leaving its argument array null.</summary>
    /// <param name="writer">The writer receiving the nodes.</param>
    /// <param name="type">The factory owner.</param>
    /// <param name="method">The public factory name.</param>
    private static void StartOmittedArgumentsFactory(XamlObjectWriter writer, Type type, string method)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(type));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(method);
        writer.WriteEndMember();
    }

    /// <summary>A public factory that fails inside the elevated callback.</summary>
    public sealed class RetryEdgeFactoryRoot
    {
        /// <summary>Gets or sets fixture instance state.</summary>
        public object? Marker { get; set; }

        /// <summary>Requests fallback first, then throws an explicit invocation wrapper.</summary>
        /// <returns>The factory result, which this fixture never produces.</returns>
        public static RetryEdgeFactoryRoot Create()
        {
            var state = FactoryRetryEdgeState.Current!;
            state.Calls++;
            throw state.Calls == 1 ? state.FirstFailure : state.SecondFailure;
        }
    }

    /// <summary>Isolates callback counters and exception identities across asynchronous flows.</summary>
    private sealed class FactoryRetryEdgeState : IDisposable
    {
        /// <summary>The scope local to the current asynchronous test flow.</summary>
        private static readonly AsyncLocal<FactoryRetryEdgeState?> Active = new();

        /// <summary>The preceding scope restored on disposal.</summary>
        private readonly FactoryRetryEdgeState? _previous;

        /// <summary>Initializes a new instance of the <see cref="FactoryRetryEdgeState"/> class.</summary>
        private FactoryRetryEdgeState()
        {
            _previous = Active.Value;
            SecondFailure = new(KnownInner);
        }

        /// <summary>Gets the active scope.</summary>
        public static FactoryRetryEdgeState? Current => Active.Value;

        /// <summary>Gets the transparent callback failure requesting fallback.</summary>
        public MissingMethodException FirstFailure { get; } = new("transparent factory callback");

        /// <summary>Gets the exact inner failure preserved by the writer.</summary>
        public InvalidOperationException KnownInner { get; } = new("elevated factory callback");

        /// <summary>Gets the explicit wrapper thrown by the elevated callback.</summary>
        public TargetInvocationException SecondFailure { get; }

        /// <summary>Gets or sets the callback count.</summary>
        public int Calls { get; set; }

        /// <summary>Installs a scope synchronously in the caller's execution context.</summary>
        /// <returns>The scope restoring the preceding state.</returns>
        public static FactoryRetryEdgeState Activate()
        {
            FactoryRetryEdgeState state = new();
            Active.Value = state;
            return state;
        }

        /// <inheritdoc/>
        public void Dispose() => Active.Value = _previous;
    }
}
