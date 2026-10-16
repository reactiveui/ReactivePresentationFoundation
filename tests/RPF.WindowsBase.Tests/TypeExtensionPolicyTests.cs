// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>Exercises public TypeExtension policies observed through the official managed public API.</summary>
public sealed partial class TypeExtensionPolicyTests
{
    /// <summary>Independent cases use new instances and real user-provided resolver services.</summary>
    private static readonly Dictionary<string, Action> Policies = new(StringComparer.Ordinal)
    {
        ["healthy-type"] = DirectType,
        ["healthy-name"] = ResolveName,
        ["default-null-provider"] = static () => MissingInitialValue(useProvider: false),
        ["default-provider"] = static () => MissingInitialValue(useProvider: true),
        ["ctor-name-null"] = NullNameConstructor,
        ["ctor-name-empty"] = static () => NameConstructor(string.Empty),
        ["ctor-name-whitespace"] = static () => NameConstructor(" \t "),
        ["ctor-name-value"] = static () => NameConstructor("sample:Type"),
        ["ctor-type-null"] = NullTypeConstructor,
        ["ctor-type-value"] = DirectType,
        ["set-type-null"] = static () => NullSetter(setName: false, populated: true),
        ["set-name-null"] = static () => NullSetter(setName: true, populated: true),
        ["set-type-null-default"] = static () => NullSetter(setName: false, populated: false),
        ["set-name-null-default"] = static () => NullSetter(setName: true, populated: false),
        ["type-then-name"] = static () => CrossingSetters(typeFirst: true, "second:Type"),
        ["name-then-type"] = static () => CrossingSetters(typeFirst: false, "first:Type"),
        ["set-name-empty"] = static () => CrossingSetters(typeFirst: true, string.Empty),
        ["set-name-whitespace"] = static () => CrossingSetters(typeFirst: true, " \t "),
        ["provider-null"] = NullProvider,
        ["service-missing"] = static () => FailedService(ServiceFailure.Missing),
        ["service-wrong"] = static () => FailedService(ServiceFailure.Wrong),
        ["service-throw"] = static () => FailedService(ServiceFailure.Throws),
        ["resolver-null"] = static () => FailedResolver(throws: false),
        ["resolver-throw"] = static () => FailedResolver(throws: true),
        ["repeat-provider"] = RepeatedProviders,
        ["rename-after-resolution"] = static () => ResetCache(setType: false, equalValue: false),
        ["type-after-resolution"] = static () => ResetCache(setType: true, equalValue: false),
        ["getservice-mutate-name"] = static () => SuccessfulMutation(inService: true, setName: true),
        ["getservice-mutate-type"] = static () => SuccessfulMutation(inService: true, setName: false),
        ["resolve-mutate-name"] = static () => SuccessfulMutation(inService: false, setName: true),
        ["resolve-mutate-type"] = static () => SuccessfulMutation(inService: false, setName: false),
        ["getservice-reenter"] = static () => NestedSuccess(inService: true),
        ["resolve-reenter"] = static () => NestedSuccess(inService: false),
        ["descriptor"] = DescriptorAndDerivation,
        ["cached-null-provider"] = CachedNullProvider,
        ["equal-name-after-cache"] = static () => ResetCache(setType: false, equalValue: true),
        ["equal-type-after-cache"] = static () => ResetCache(setType: true, equalValue: true),
        ["getservice-type-throw"] = static () => FailedMutation(inService: true, throws: true, setName: false),
        ["resolve-type-throw"] = static () => FailedMutation(inService: false, throws: true, setName: false),
        ["resolve-type-null"] = static () => FailedMutation(inService: false, throws: false, setName: false),
        ["resolve-name-null"] = static () => FailedMutation(inService: false, throws: false, setName: true),
        ["resolve-nested-then-null"] = NestedThenNull,
        ["getservice-type-missing"] = static () => FailedMutation(inService: true, throws: false, setName: false),
    };

    /// <summary>Each row checks an independently observed constructor, setter, service, descriptor or callback policy.</summary>
    /// <param name="scenario">The frozen public oracle's case identity.</param>
    /// <returns>The completed assertions.</returns>
    [Test]
    [Arguments("healthy-type")]
    [Arguments("healthy-name")]
    [Arguments("default-null-provider")]
    [Arguments("default-provider")]
    [Arguments("ctor-name-null")]
    [Arguments("ctor-name-empty")]
    [Arguments("ctor-name-whitespace")]
    [Arguments("ctor-name-value")]
    [Arguments("ctor-type-null")]
    [Arguments("ctor-type-value")]
    [Arguments("set-type-null")]
    [Arguments("set-name-null")]
    [Arguments("set-type-null-default")]
    [Arguments("set-name-null-default")]
    [Arguments("type-then-name")]
    [Arguments("name-then-type")]
    [Arguments("set-name-empty")]
    [Arguments("set-name-whitespace")]
    [Arguments("provider-null")]
    [Arguments("service-missing")]
    [Arguments("service-wrong")]
    [Arguments("service-throw")]
    [Arguments("resolver-null")]
    [Arguments("resolver-throw")]
    [Arguments("repeat-provider")]
    [Arguments("rename-after-resolution")]
    [Arguments("type-after-resolution")]
    [Arguments("getservice-mutate-name")]
    [Arguments("getservice-mutate-type")]
    [Arguments("resolve-mutate-name")]
    [Arguments("resolve-mutate-type")]
    [Arguments("getservice-reenter")]
    [Arguments("resolve-reenter")]
    [Arguments("descriptor")]
    [Arguments("cached-null-provider")]
    [Arguments("equal-name-after-cache")]
    [Arguments("equal-type-after-cache")]
    [Arguments("getservice-type-throw")]
    [Arguments("resolve-type-throw")]
    [Arguments("resolve-type-null")]
    [Arguments("resolve-name-null")]
    [Arguments("resolve-nested-then-null")]
    [Arguments("getservice-type-missing")]
    public Task ObservedPublicPolicy(string scenario)
    {
        Require(Policies.TryGetValue(scenario, out var policy), "Every admitted case has an operational assertion.");
        policy!();
        return Task.CompletedTask;
    }
}
