// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks callback exception retry against the pinned WPF factory runtime.</summary>
/// <remarks>
/// PartialTrustTolerantRuntime.CreateWithFactoryMethod at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d retries MissingMethodException and
/// MethodAccessException from the transparent runtime when an elevated runtime exists.
/// ClrObjectRuntime.InvokeFactoryMethod unwraps TargetInvocationException before that
/// filter, so a public factory callback can trigger the same fallback as binding.
/// These expectations are source-derived checks, not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The callback failure admitted by the missing-method retry filter.</summary>
    private const int FactoryMissingMethodFailure = 0;

    /// <summary>The callback failure admitted by the method-access retry filter.</summary>
    private const int FactoryMethodAccessFailure = 1;

    /// <summary>The unrelated callback failure excluded from the retry filter.</summary>
    private const int FactoryUnrelatedFailure = 2;

    /// <summary>Only access-enabled retry filters invoke a failing public factory twice.</summary>
    /// <param name="failureKind">The first callback exception.</param>
    /// <param name="access">Whether the writer has an assembly access grant.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(FactoryMissingMethodFailure, false)]
    [Arguments(FactoryMissingMethodFailure, true)]
    [Arguments(FactoryMethodAccessFailure, false)]
    [Arguments(FactoryMethodAccessFailure, true)]
    [Arguments(FactoryUnrelatedFailure, false)]
    [Arguments(FactoryUnrelatedFailure, true)]
    public async Task PublicFactoryCallbackRetryRequiresAccessAndFilteredException(int failureKind, bool access)
    {
        using var state = FactoryRetryState.Activate(failureKind);
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, access ? AssemblyFactoryAccess : NoFactoryAccess);
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            StartRetryFactory(writer);
            if (access && failureKind != FactoryUnrelatedFailure)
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

            // An error leaves an incomplete object scope; Clear must also allow fresh construction.
            writer.Clear();
            StartRetryFactory(writer);
            writer.WriteEndObject();
            await Assert.That(state.Calls).IsEqualTo(BothInvokerAttempts);
            await Assert.That(state.Result).IsNotNull();
            await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Writes the public zero-argument factory and explicit empty arguments.</summary>
    /// <param name="writer">The writer receiving the factory nodes.</param>
    private static void StartRetryFactory(XamlObjectWriter writer)
    {
        writer.WriteStartObject(writer.SchemaContext.GetXamlType(typeof(RetryFactoryRoot)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue(nameof(RetryFactoryRoot.Create));
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteEndMember();
    }

    /// <summary>A public factory whose first callback fails before it can return an instance.</summary>
    public sealed class RetryFactoryRoot
    {
        /// <summary>Initializes a new instance of the <see cref="RetryFactoryRoot"/> class.</summary>
        private RetryFactoryRoot()
        {
        }

        /// <summary>Fails once, then returns the identity recorded by this test's isolated state.</summary>
        /// <returns>The successfully constructed root.</returns>
        public static RetryFactoryRoot Create()
        {
            var state = FactoryRetryState.Current!;
            state.Calls++;
            if (state.Calls == 1)
            {
                throw state.Failure;
            }

            return state.Result = new();
        }
    }

    /// <summary>Isolates callback counters and failure identity across parallel test cases.</summary>
    private sealed class FactoryRetryState : IDisposable
    {
        /// <summary>The state local to the current asynchronous test flow.</summary>
        private static readonly AsyncLocal<FactoryRetryState?> Active = new();

        /// <summary>The state restored when this test completes.</summary>
        private readonly FactoryRetryState? _previous;

        /// <summary>Initializes a new instance of the <see cref="FactoryRetryState"/> class.</summary>
        /// <param name="failureKind">The callback exception selected by the test.</param>
        private FactoryRetryState(int failureKind)
        {
            _previous = Active.Value;
            Failure = failureKind switch
            {
                FactoryMissingMethodFailure => new MissingMethodException("factory callback missing method"),
                FactoryMethodAccessFailure => new MethodAccessException("factory callback method access"),
                _ => new InvalidOperationException("factory callback unrelated failure"),
            };
        }

        /// <summary>Gets the current test's callback state.</summary>
        public static FactoryRetryState? Current => Active.Value;

        /// <summary>Gets the exact exception thrown by the initial invocation.</summary>
        public Exception Failure { get; }

        /// <summary>Gets or sets the number of factory callback invocations.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the instance returned by a successful invocation.</summary>
        public RetryFactoryRoot? Result { get; set; }

        /// <summary>Activates callback state synchronously in the caller's execution context.</summary>
        /// <param name="failureKind">The callback exception selected by the test.</param>
        /// <returns>The scope restoring the preceding state.</returns>
        public static FactoryRetryState Activate(int failureKind)
        {
            FactoryRetryState state = new(failureKind);
            Active.Value = state;
            return state;
        }

        /// <inheritdoc/>
        public void Dispose() => Active.Value = _previous;
    }
}
