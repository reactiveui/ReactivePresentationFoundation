// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks captured dictionary identity and subsequent live lookup against pinned WPF source.</summary>
public sealed partial class XamlNameScopeCompletionParityTests
{
    /// <summary>The name registered directly on an enclosing scope.</summary>
    private const string SeedName = "seed";

    /// <summary>The name registered after a completed resolver was captured.</summary>
    private const string LateName = "late";

    /// <summary>The name shared by nested scope dictionaries.</summary>
    private const string ShadowedName = "same";

    /// <summary>Clear replaces the root dictionary without clearing dictionaries captured by existing subscriptions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearPreservesCapturedRootDictionaryAndLaterMutations()
    {
        using var writer = new XamlObjectWriter(new());
        var first = StartRoot(writer, FirstRootName);
        var senders = new List<IXamlNameResolver>();
        first.First!.OnNameScopeInitializationComplete += (sender, _) => senders.Add((IXamlNameResolver)sender!);
        var firstScope = writer.RootNameScope;
        writer.WriteEndObject();
        await Assert.That(writer.RootNameScope).IsSameReferenceAs(firstScope);
        var completed = senders[0];
        var beforeMutation = completed.GetAllNamesAndValuesInScope();
        writer.Clear();

        var second = StartRoot(writer, SecondRootName);
        var secondScope = writer.RootNameScope;
        await Assert.That(secondScope).IsNotSameReferenceAs(firstScope);
        await Assert.That(firstScope.FindName(FirstRootName)).IsSameReferenceAs(first);
        await Assert.That(secondScope.FindName(FirstRootName)).IsNull();
        var late = new object();
        firstScope.RegisterName(LateName, late);
        await Assert.That(completed.Resolve(LateName, out var initialized)).IsSameReferenceAs(late);
        await Assert.That(initialized).IsTrue();
        var originalNames = new List<KeyValuePair<string, object>>(beforeMutation);
        await Assert.That(originalNames.Count).IsEqualTo(1);
        await Assert.That(originalNames[0].Key).IsEqualTo(FirstRootName);
        await Assert.That(new List<KeyValuePair<string, object>>(completed.GetAllNamesAndValuesInScope()).Count).IsEqualTo(SubscribersPerWave);
        writer.WriteEndObject();

        await Assert.That(senders.Count).IsEqualTo(SubscribersPerWave);
        await Assert.That(senders[^1].Resolve(FirstRootName)).IsSameReferenceAs(first);
        await Assert.That(senders[^1].Resolve(LateName)).IsSameReferenceAs(late);
        await Assert.That(senders[^1].Resolve(SecondRootName)).IsNull();
        await Assert.That(secondScope.FindName(SecondRootName)).IsSameReferenceAs(second);
        firstScope.UnregisterName(FirstRootName);
        await Assert.That(completed.Resolve(FirstRootName, out initialized)).IsNull();
        await Assert.That(initialized).IsFalse();
        await Assert.That(senders[^1].Resolve(FirstRootName)).IsNull();
        var currentNames = new List<KeyValuePair<string, object>>(completed.GetAllNamesAndValuesInScope());
        await Assert.That(currentNames.Count).IsEqualTo(1);
        await Assert.That(currentNames[0].Value).IsSameReferenceAs(late);
    }

    /// <summary>External dictionary registration policy determines whether later root names share the captured dictionary.</summary>
    /// <param name="registerExternal">Whether root names register directly on the external dictionary.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExternalDictionaryRemainsSharedAcrossClear(bool registerExternal)
    {
        var external = new NameScope();
        var seed = new object();
        external.RegisterName(SeedName, seed);
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = external,
            RegisterNamesOnExternalNamescope = registerExternal,
        });
        var first = StartRoot(writer, FirstRootName);
        var firstScope = writer.RootNameScope;
        var senders = new List<IXamlNameResolver>();
        first.First!.OnNameScopeInitializationComplete += (sender, _) => senders.Add((IXamlNameResolver)sender!);
        writer.WriteEndObject();
        if (registerExternal)
        {
            await Assert.That(firstScope).IsSameReferenceAs(external);
        }
        else
        {
            await Assert.That(firstScope).IsNotSameReferenceAs(external);
        }

        await Assert.That(senders[0].Resolve(SeedName)).IsSameReferenceAs(seed);
        writer.Clear();
        var second = StartRoot(writer, SecondRootName);
        var secondScope = writer.RootNameScope;
        var late = new object();
        external.RegisterName(LateName, late);
        await Assert.That(senders[0].Resolve(LateName, out var initialized)).IsSameReferenceAs(late);
        await Assert.That(initialized).IsTrue();
        await Assert.That(senders[0].Resolve(SecondRootName)).IsSameReferenceAs(registerExternal ? second : null);
        writer.WriteEndObject();
        await Assert.That(senders.Count).IsEqualTo(SubscribersPerWave);
        await Assert.That(senders[^1].Resolve(FirstRootName)).IsSameReferenceAs(first);
        await Assert.That(senders[^1].Resolve(SecondRootName)).IsSameReferenceAs(registerExternal ? second : null);
        await Assert.That(senders[^1].Resolve(LateName)).IsSameReferenceAs(late);
        var visibleNames = new Dictionary<string, object>(senders[^1].GetAllNamesAndValuesInScope(), StringComparer.Ordinal);
        await Assert.That(visibleNames.TryGetValue(LateName, out var lateValue)).IsTrue();
        await Assert.That(lateValue).IsSameReferenceAs(late);
        await AssertExternalScopeIdentity(registerExternal, external, firstScope, secondScope, first, second);

        external.UnregisterName(SeedName);
        await Assert.That(senders[0].Resolve(SeedName, out initialized)).IsNull();
        await Assert.That(initialized).IsFalse();
        var remainingNames = new Dictionary<string, object>(senders[^1].GetAllNamesAndValuesInScope(), StringComparer.Ordinal);
        await Assert.That(remainingNames.ContainsKey(SeedName)).IsFalse();
    }

    /// <summary>The closest captured dictionary wins duplicate names and enumeration removes outer duplicates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalNameShadowsExternalNameUntilLocalRegistrationIsRemoved()
    {
        var external = new NameScope();
        var outer = new object();
        external.RegisterName(ShadowedName, outer);
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings { ExternalNameScope = external });
        var root = StartRoot(writer, ShadowedName);
        IXamlNameResolver? completed = null;
        root.First!.OnNameScopeInitializationComplete += (sender, _) => completed = (IXamlNameResolver)sender!;
        var local = writer.RootNameScope;
        writer.WriteEndObject();
        var snapshot = completed!.GetAllNamesAndValuesInScope();
        await Assert.That(completed.Resolve(ShadowedName)).IsSameReferenceAs(root);
        local.UnregisterName(ShadowedName);
        await Assert.That(completed.Resolve(ShadowedName, out var initialized)).IsSameReferenceAs(outer);
        await Assert.That(initialized).IsTrue();
        var currentNames = new List<KeyValuePair<string, object>>(completed.GetAllNamesAndValuesInScope());
        await Assert.That(currentNames.Count).IsEqualTo(1);
        await Assert.That(currentNames[0].Value).IsSameReferenceAs(outer);
        var originalNames = new List<KeyValuePair<string, object>>(snapshot);
        await Assert.That(originalNames.Count).IsEqualTo(1);
        await Assert.That(originalNames[0].Value).IsSameReferenceAs(root);
    }

    /// <summary>A plain external scope provides live lookup while enumeration contains only registrations made through its wrapper.</summary>
    /// <param name="registerExternal">Whether roots register through the external scope wrapper.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LookupOnlyExternalScopeRetainsLiveLookupAndWrapperEnumeration(bool registerExternal)
    {
        var external = new LookupOnlyScope();
        var seed = new object();
        external.RegisterName(SeedName, seed);
        using var writer = new XamlObjectWriter(new(), new XamlObjectWriterSettings
        {
            ExternalNameScope = external,
            RegisterNamesOnExternalNamescope = registerExternal,
        });
        var first = StartRoot(writer, FirstRootName);
        IXamlNameResolver? completed = null;
        first.First!.OnNameScopeInitializationComplete += (sender, _) => completed = (IXamlNameResolver)sender!;
        writer.WriteEndObject();
        await Assert.That(completed!.Resolve(SeedName)).IsSameReferenceAs(seed);
        var initialNames = new List<KeyValuePair<string, object>>(completed.GetAllNamesAndValuesInScope());
        await Assert.That(initialNames.Count).IsEqualTo(1);
        await Assert.That(initialNames[0].Key).IsEqualTo(FirstRootName);
        writer.Clear();
        var second = StartRoot(writer, SecondRootName);
        var late = new object();
        external.RegisterName(LateName, late);
        writer.WriteEndObject();

        await Assert.That(completed.Resolve(LateName)).IsSameReferenceAs(late);
        await Assert.That(completed.Resolve(SecondRootName)).IsSameReferenceAs(registerExternal ? second : null);
        var names = new Dictionary<string, object>(completed.GetAllNamesAndValuesInScope(), StringComparer.Ordinal);
        await Assert.That(names.Count).IsEqualTo(registerExternal ? SubscribersPerWave : 1);
        await Assert.That(names[FirstRootName]).IsSameReferenceAs(first);
        await Assert.That(names.ContainsKey(SeedName)).IsFalse();
        await Assert.That(names.ContainsKey(LateName)).IsFalse();
        if (!registerExternal)
        {
            return;
        }

        await Assert.That(names[SecondRootName]).IsSameReferenceAs(second);
    }

    /// <summary>Checks root scope identity and registration according to the external-scope policy.</summary>
    /// <param name="registerExternal">Whether graph roots share the external dictionary.</param>
    /// <param name="external">The caller's external scope.</param>
    /// <param name="firstScope">The first graph's scope.</param>
    /// <param name="secondScope">The second graph's scope.</param>
    /// <param name="first">The first graph root.</param>
    /// <param name="second">The second graph root.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertExternalScopeIdentity(
        bool registerExternal,
        NameScope external,
        System.Windows.Markup.INameScope firstScope,
        System.Windows.Markup.INameScope secondScope,
        object first,
        object second)
    {
        if (registerExternal)
        {
            await Assert.That(secondScope).IsSameReferenceAs(firstScope);
            await Assert.That(external.FindName(FirstRootName)).IsSameReferenceAs(first);
            await Assert.That(external.FindName(SecondRootName)).IsSameReferenceAs(second);
        }
        else
        {
            await Assert.That(secondScope).IsNotSameReferenceAs(firstScope);
            await Assert.That(external.FindName(FirstRootName)).IsNull();
            await Assert.That(external.FindName(SecondRootName)).IsNull();
        }
    }
}
