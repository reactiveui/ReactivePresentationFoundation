// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Xaml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the canonical name-resolution contract and an application-owned service exchange.</summary>
public sealed partial class XamlNameResolverTests
{
    /// <summary>The canonical number of methods, including event and property accessors.</summary>
    private const int CallableCount = 8;

    /// <summary>The application's existing-object name.</summary>
    private const string ExistingName = "existing";

    /// <summary>The application's forward-reference name.</summary>
    private const string LaterName = "later";

    /// <summary>Preserves the complete declared shape and canonical argument names.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task CanonicalInterfaceShape()
    {
        var type = typeof(IXamlNameResolver);
        await Assert.That(type.Assembly.GetName().Name).IsEqualTo("System.Xaml");
        await Assert.That(type.IsInterface && type.IsPublic && type.GetInterfaces().Length == 0).IsTrue();
        await Assert.That(type.GetMethods().Length).IsEqualTo(CallableCount);
        await Assert.That(type.GetProperties().Length).IsEqualTo(1);
        await Assert.That(type.GetProperties()[0].Name).IsEqualTo(nameof(IXamlNameResolver.IsFixupTokenAvailable));
        await Assert.That(type.GetEvents().Length).IsEqualTo(1);
        var completion = type.GetEvents()[0];
        await Assert.That(completion.Name).IsEqualTo(nameof(IXamlNameResolver.OnNameScopeInitializationComplete));
        await Assert.That(completion.EventHandlerType).IsEqualTo(typeof(EventHandler));
        foreach (var method in type.GetMethods())
        {
            await Assert.That(method.IsAbstract && method.IsVirtual && !method.IsFinal).IsTrue();
        }

        var resolve = type.GetMethod(nameof(IXamlNameResolver.Resolve), [typeof(string), typeof(bool).MakeByRefType()])!;
        await Assert.That(resolve.GetParameters()[0].Name).IsEqualTo("name");
        await Assert.That(resolve.GetParameters()[1].Name).IsEqualTo("isFullyInitialized");
        await Assert.That(resolve.GetParameters()[1].IsOut).IsTrue();
        var fixup = type.GetMethod(nameof(IXamlNameResolver.GetFixupToken), [typeof(IEnumerable<string>), typeof(bool)])!;
        await Assert.That(fixup.GetParameters()[0].Name).IsEqualTo("names");
        await Assert.That(fixup.GetParameters()[1].Name).IsEqualTo("canAssignDirectly");
    }

    /// <summary>Reference positions, including generic arguments and event accessors, remain nullable-oblivious.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task NullableReferencePositionsAreOblivious()
    {
        var context = new NullabilityInfoContext();
        foreach (var method in typeof(IXamlNameResolver).GetMethods())
        {
            await CheckNullability(context.Create(method.ReturnParameter));
            foreach (var parameter in method.GetParameters())
            {
                await CheckNullability(context.Create(parameter));
            }
        }
    }

    /// <summary>A markup consumer resolves existing objects and requests tokens through the supplied service.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ApplicationServiceResolvesNamesAndCreatesForwardTokens()
    {
        var service = new ResolverService();
        var existingTarget = new object();
        service.Register(ExistingName, existingTarget, initialized: false);
        IXamlNameResolver resolver = service;
        var extension = new ResolveExtension(ExistingName);
        await Assert.That(ReferenceEquals(extension.ProvideValue(service), existingTarget)).IsTrue();
        await Assert.That(ReferenceEquals(resolver.Resolve(name: ExistingName, out var initialized), existingTarget)).IsTrue();
        await Assert.That(initialized).IsFalse();
        service.Register(ExistingName, existingTarget, initialized: true);
        await Assert.That(ReferenceEquals(resolver.Resolve(name: ExistingName, out initialized), existingTarget) && initialized).IsTrue();
        using var visible = resolver.GetAllNamesAndValuesInScope().GetEnumerator();
        await Assert.That(visible.MoveNext()).IsTrue();
        await Assert.That(visible.Current.Value).IsSameReferenceAs(existingTarget);
        await Assert.That(visible.MoveNext()).IsFalse();

        var pending = (FixupToken)new ResolveExtension(LaterName).ProvideValue(service);
        await Assert.That(pending.Names.Length == 1 && pending.Names[0] == LaterName && pending.CanAssignDirectly).IsTrue();
        var indirect = (FixupToken)resolver.GetFixupToken(names: ["first", "second"]);
        await Assert.That(indirect.Names.Length == 2 && indirect.Names[0] == "first" && indirect.Names[1] == "second" && !indirect.CanAssignDirectly).IsTrue();
        var laterTarget = new object();
        service.Register(LaterName, laterTarget, initialized: true);
        await Assert.That(ReferenceEquals(new ResolveExtension(pending.Names[0]).ProvideValue(service), laterTarget)).IsTrue();
    }

    /// <summary>Completion events preserve the provider sender and allow ordinary subscription removal.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    public async Task ApplicationServicePublishesInitializationCompletion()
    {
        var service = new ResolverService();
        IXamlNameResolver resolver = service;
        var senders = new List<object?>();
        EventHandler handler = (sender, _) => senders.Add(sender);
        resolver.OnNameScopeInitializationComplete += handler;
        await Assert.That(resolver.IsFixupTokenAvailable).IsTrue();
        service.Complete();
        await Assert.That(senders.Count).IsEqualTo(1);
        await Assert.That(senders[0]).IsSameReferenceAs(service);
        await Assert.That(resolver.IsFixupTokenAvailable).IsFalse();
        resolver.OnNameScopeInitializationComplete -= handler;
        service.Complete();
        await Assert.That(senders.Count).IsEqualTo(1);
    }

    /// <summary>Provider null policies can cross the oblivious contract without normalization.</summary>
    /// <returns>The completed assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1415", Justification = "The fixture intentionally verifies null calls through the canonical oblivious service interface.")]
    public async Task ApplicationServiceReportsUnresolvedNames()
    {
        IXamlNameResolver resolver = new ResolverService();
        await Assert.That(resolver.Resolve(name: null)).IsNull();
        await Assert.That(resolver.Resolve(name: "missing", out var initialized)).IsNull();
        await Assert.That(initialized).IsFalse();
        using var names = resolver.GetAllNamesAndValuesInScope().GetEnumerator();
        await Assert.That(names.MoveNext()).IsFalse();
    }

    /// <summary>Checks recursively nested reference annotations without constraining value-type metadata.</summary>
    /// <param name="info">The reflected nullable position.</param>
    /// <returns>The completed assertions.</returns>
    private static async Task CheckNullability(NullabilityInfo info)
    {
        if (!info.Type.IsValueType && !info.Type.IsByRef)
        {
            await Assert.That(info.ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(info.WriteState).IsEqualTo(NullabilityState.Unknown);
        }

        foreach (var argument in info.GenericTypeArguments)
        {
            await CheckNullability(argument);
        }
    }
}
