// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the observed public name-reference extension contract and callback behavior.</summary>
public sealed partial class ReferenceTests
{
    /// <summary>Preserves canonical ownership, metadata, nullable positions and virtual replacement.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task PublicContractAndDerivedDispatch()
    {
        var type = typeof(Reference);
        Require(type.Assembly.GetName().Name == "System.Xaml" && !type.IsSealed, "Canonical open class and owner.");
        Require(type.BaseType == typeof(MarkupExtension), "Canonical markup base.");
        Require(type.GetCustomAttribute<ContentPropertyAttribute>()?.Name == nameof(Reference.Name), "Canonical content property.");
        var property = type.GetProperty(nameof(Reference.Name))!;
        Require(property.GetCustomAttribute<ConstructorArgumentAttribute>()?.ArgumentName == "name", "Canonical constructor argument.");
        var method = type.GetMethod(nameof(Reference.ProvideValue))!;
        Require(method.IsVirtual && !method.IsFinal && method.GetBaseDefinition().DeclaringType == typeof(MarkupExtension), "Canonical reusable override slot.");
        var nullable = new NullabilityInfoContext();
        Require(nullable.Create(property).ReadState == NullabilityState.Unknown, "Oblivious name getter.");
        Require(nullable.Create(property).WriteState == NullabilityState.Unknown, "Oblivious name setter.");
        Require(nullable.Create(method.ReturnParameter).ReadState == NullabilityState.Unknown, "Oblivious result.");
        Require(nullable.Create(method.GetParameters()[0]).ReadState == NullabilityState.Unknown, "Oblivious provider.");
        Require(method.GetParameters()[0].Name == "serviceProvider", "Canonical provider parameter.");
        var constructor = type.GetConstructor([typeof(string)])!;
        Require(constructor.GetParameters()[0].Name == "name", "Canonical constructor parameter.");
        Require(nullable.Create(constructor.GetParameters()[0]).ReadState == NullabilityState.Unknown, "Oblivious constructor name.");
        MarkupExtension derived = new DerivedReference();
        Require(ReferenceEquals(derived.ProvideValue(null!), derived), "Derived override dispatch.");
        return Task.CompletedTask;
    }

    /// <summary>Construction and assignment preserve null, empty and whitespace names without normalization.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task NameStoragePreservesSuppliedValue()
    {
        Require(new Reference().Name is null, "Default name is absent.");
        foreach (var name in new string?[] { null, string.Empty, " \t", TargetName })
        {
            var extension = new Reference(name);
            Require(ReferenceEquals(extension.Name, name), "Constructor preserves supplied reference.");
            extension.Name = name;
            Require(ReferenceEquals(extension.Name, name), "Setter preserves supplied reference.");
        }

        return Task.CompletedTask;
    }

    /// <summary>Provider null checks precede service lookup, which precedes name validation.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task FailureOrderUsesProviderBeforeName()
    {
        var extension = new Reference();
        var nullProvider = Capture(() => extension.ProvideValue(null));
        Require(nullProvider is ArgumentNullException { ParamName: "serviceProvider" }, "Canonical null-provider exception.");
        var missing = new Services { Available = false };
        Require(Capture(() => extension.ProvideValue(missing)) is InvalidOperationException, "Missing resolver fails.");
        Require(missing.ServiceCalls == 1 && missing.ResolvedNames.Count == 0, "Service is requested before rejecting an absent name.");
        var valid = new Services();
        Require(Capture(() => extension.ProvideValue(valid)) is InvalidOperationException, "Missing name fails with a resolver.");
        extension.Name = string.Empty;
        Require(Capture(() => extension.ProvideValue(valid)) is InvalidOperationException, "Empty name fails with a resolver.");
        Require(valid.ResolvedNames.Count == 0, "Invalid names never reach Resolve.");
        return Task.CompletedTask;
    }

    /// <summary>Resolved objects retain identity and each evaluation observes the current provider.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task ResolvedValuesAreReturnedWithoutCaching()
    {
        var extension = new Reference(TargetName);
        var first = new object();
        var second = new object();
        var services = new Services { Resolving = _ => first };
        Require(ReferenceEquals(extension.ProvideValue(services), first), "First lookup preserves identity.");
        services.Resolving = _ => second;
        Require(ReferenceEquals(extension.ProvideValue(services), second), "Second lookup observes new state.");
        Require(services.ServiceCalls == RepeatedLookups && services.ResolvedNames.Count == RepeatedLookups, "No provider or result cache.");
        Require(services.TokenNames.Count == 0, "Resolved values bypass fixups.");
        return Task.CompletedTask;
    }

    /// <summary>Missing values request a fresh one-name direct-assignment token, including whitespace and null results.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task UnresolvedValuesUseDirectFixupTokens()
    {
        var extension = new Reference(" \t");
        var token = new object();
        var services = new Services { CreatingToken = () => token };
        Require(ReferenceEquals(extension.ProvideValue(services), token), "Opaque token identity is retained.");
        var names = (string[])services.TokenNames[0];
        Require(names.Length == 1 && names[0] == extension.Name && services.AssignmentPolicies[0], "One current untrimmed name and direct assignment.");
        services.CreatingToken = null;
        Require(extension.ProvideValue(services) is null, "Null tokens are returned unchanged.");
        Require(!ReferenceEquals(services.TokenNames[0], services.TokenNames[1]), "Each request owns a fresh names array.");
        return Task.CompletedTask;
    }

    /// <summary>Service and resolver callbacks control subsequent name reads without retries or post-lookup validation.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task CallbackNameMutationsRemainAuthoritative()
    {
        var extension = new Reference();
        var services = new Services { GettingService = () => extension.Name = TargetName };
        services.Resolving = _ =>
        {
            extension.Name = ReplacementName;
            return null;
        };
        _ = extension.ProvideValue(services);
        Require(services.ResolvedNames[0] == TargetName, "Service callback supplies the validated lookup name.");
        Require(((string[])services.TokenNames[0])[0] == ReplacementName, "Resolver callback supplies the token name.");
        services.Resolving = _ =>
        {
            extension.Name = null;
            return null;
        };
        _ = extension.ProvideValue(services);
        Require(((string[])services.TokenNames[1])[0] is null && extension.Name is null, "Cleared names reach the fixup unchanged.");
        return Task.CompletedTask;
    }

    /// <summary>Provider, resolver and token errors propagate with their original identities.</summary>
    /// <returns>The completed test.</returns>
    [Test]
    public Task CallbackExceptionsRetainIdentity()
    {
        var extension = new Reference(TargetName);
        var failure = new InvalidDataException("Application callback failure.");
        var services = new Services { GettingService = () => throw failure };
        Require(ReferenceEquals(Capture(() => extension.ProvideValue(services)), failure), "Provider error identity.");
        services.GettingService = null;
        services.Resolving = _ => throw failure;
        Require(ReferenceEquals(Capture(() => extension.ProvideValue(services)), failure), "Resolver error identity.");
        services.Resolving = null;
        services.CreatingToken = () => throw failure;
        Require(ReferenceEquals(Capture(() => extension.ProvideValue(services)), failure), "Token error identity.");
        return Task.CompletedTask;
    }
}
