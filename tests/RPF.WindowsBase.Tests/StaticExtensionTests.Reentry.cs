// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace RPF.WindowsBase.Tests;

/// <summary>Records application callbacks and original errors at the public service/getter boundaries.</summary>
public sealed partial class StaticExtensionTests
{
    /// <summary>The initial delimiter is reused with live member text after either callback.</summary>
    /// <param name="provider">Whether mutation happens while acquiring services.</param>
    /// <param name="shortText">Whether the changed string is too short for the initial delimiter.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(true, true)]
    [Arguments(false, true)]
    public Task MemberMutationKeepsInitialDelimiter(bool provider, bool shortText)
    {
        var extension = Qualified();
        var services = new Services(typeof(Members));
        Action mutation = () => extension.Member = shortText ? "x" : "x.Padding12345Number";
        if (provider)
        {
            services.BeforeService = mutation;
        }
        else
        {
            services.BeforeResolve = mutation;
        }

        if (shortText)
        {
            Require(Capture(() => extension.ProvideValue(services)) is ArgumentOutOfRangeException { ParamName: "startIndex" }, "Initial index remains observable.");
        }
        else
        {
            Require(extension.ProvideValue(services) is SampleNumber, "Original delimiter selects Number31, not reparsed full-name47 or original reference.");
        }

        Require(services.LastName == "probe:Members" && services.ResolveCalls == 1, "Initial type prefix remains selected.");
        Require(extension.Member == (shortText ? "x" : "x.Padding12345Number"), "Callback state is not rolled back.");
        return Task.CompletedTask;
    }

    /// <summary>Type mutations persist but do not replace the current resolver's selected type.</summary>
    /// <param name="provider">Whether mutation happens while acquiring services.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public Task MemberTypeMutationRetainsSelectedResolution(bool provider)
    {
        var extension = Qualified();
        var services = new Services(typeof(Members));
        Action mutation = () => extension.MemberType = typeof(OtherMembers);
        if (provider)
        {
            services.BeforeService = mutation;
        }
        else
        {
            services.BeforeResolve = mutation;
        }

        Require(ReferenceEquals(extension.ProvideValue(services), Members.Reference), "Outer call uses the resolver's returned type.");
        Require(extension.MemberType == typeof(OtherMembers), "New explicit type remains installed.");
        return Task.CompletedTask;
    }

    /// <summary>Nested same-instance resolution can succeed or reject independently without canceling outer lookup.</summary>
    /// <param name="rejected">Whether nested service resolution rejects.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    [SuppressMessage("Maintainability", "CA1508", Justification = "The resolver executes the one-shot callback and assigns the captured nested error.")]
    public Task NestedResolution(bool rejected)
    {
        var extension = Qualified();
        var services = new Services(typeof(Members));
        object? nested = null;
        Exception? nestedError = null;
        services.BeforeResolve = () => nestedError = Capture(() => nested = extension.ProvideValue(new Services(typeof(Members)) { Missing = rejected }));
        Require(ReferenceEquals(extension.ProvideValue(services), Members.Reference), "Outer resolution remains operational.");
        Require(rejected ? nestedError is ArgumentException : nestedError is null && ReferenceEquals(nested, Members.Reference), "Nested actual outcome is retained.");
        return Task.CompletedTask;
    }

    /// <summary>Getter callback state can change while its current result remains the selected result.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task GetterMutationAndNestedEvaluation()
    {
        Members.Reset();
        try
        {
            var extension = Typed(nameof(Members.Property));
            Members.BeforeRead = () => extension.Member = nameof(Members.Number);
            Require(ReferenceEquals(extension.ProvideValue(null!), Members.Reference), "Getter returns its original result.");
            Require(extension.Member == nameof(Members.Number), "Getter mutation persists.");
            extension.Member = nameof(Members.Property);
            object? nested = null;
            Members.BeforeRead = () => nested = extension.ProvideValue(null!);
            Require(ReferenceEquals(extension.ProvideValue(null!), Members.Reference) && ReferenceEquals(nested, Members.Reference), "Finite nested getter values.");
            Require(Members.Reads == NestedGetterCalls, "One mutation getter plus two nested getter executions.");
        }
        finally
        {
            Members.Reset();
        }

        return Task.CompletedTask;
    }

    /// <summary>Application service failures preserve identity and reflection getter failures preserve the wrapper.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public Task OriginalErrorsAndMalformedValues()
    {
        var marker = new InvalidOperationException("own-static-marker");
        Require(ReferenceEquals(Capture(() => Qualified().ProvideValue(new Services(typeof(Members)) { ServiceFailure = marker })), marker), "Provider error identity.");
        Require(ReferenceEquals(Capture(() => Qualified().ProvideValue(new Services(typeof(Members)) { ResolveFailure = marker })), marker), "Resolver error identity.");
        Require(Capture(static () => Qualified().ProvideValue(new Services(typeof(Members)) { NullType = true })) is NullReferenceException, "No improved null-resolver policy.");
        Require(ReferenceEquals(Typed(nameof(Members.Reference)).ProvideValue(new Services(typeof(Members)) { ServiceFailure = marker }), Members.Reference), "Explicit type bypasses provider.");
        Members.Reset();
        try
        {
            Members.Failure = marker;
            var getterError = Capture(static () => Typed(nameof(Members.Property)).ProvideValue(null!));
            Require(getterError is TargetInvocationException error && ReferenceEquals(error.InnerException, marker), "Getter wrapper and inner identity.");
        }
        finally
        {
            Members.Reset();
        }

        foreach (var text in new[] { string.Empty, " ", ".", "probe:Members", ".Reference", "probe:Members.", "probe:Members.Reference.More" })
        {
            Require(Capture(() => new System.Windows.Markup.StaticExtension(text).ProvideValue(new Services(typeof(Members)))) is ArgumentException { ParamName: null }, "Malformed member error.");
        }

        return Task.CompletedTask;
    }
}
