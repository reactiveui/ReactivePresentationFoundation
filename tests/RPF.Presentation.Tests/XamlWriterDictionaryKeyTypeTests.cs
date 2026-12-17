// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows.Markup.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks the XAML writer's dictionary key-type discovery.</summary>
[NotInParallel]
public sealed class XamlWriterDictionaryKeyTypeTests
{
    /// <summary>The collection-schema reflection feature switch.</summary>
    private const string ReflectionSwitch = "RPF.XamlCollectionSchemaReflectionFallbackEnabled";

    /// <summary>Generic and non-generic dictionaries preserve their key types in each discovery mode.</summary>
    /// <param name="reflectionEnabled">Whether unrestricted schema reflection is enabled.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DictionaryKeyTypeUsesSchemaDiscovery(bool reflectionEnabled)
    {
        RPF.XamlCollectionSchemaRegistry.Register(typeof(Dictionary<int, string>));
        RPF.XamlCollectionSchemaRegistry.Register(typeof(Dictionary<string, int>));
        RPF.XamlCollectionSchemaRegistry.Register(typeof(Hashtable));
        var previous = !AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) || enabled;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, reflectionEnabled);
            await Assert.That(GetKeyType(new Dictionary<int, string>())).IsEqualTo(typeof(int));
            await Assert.That(GetKeyType(new Dictionary<string, int>())).IsEqualTo(typeof(string));
            await Assert.That(GetKeyType(new Hashtable())).IsEqualTo(typeof(object));
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Registered-only discovery reports missing dictionary metadata instead of reflecting over it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredDictionaryReportsMissingSchemaMetadata()
    {
        var previous = !AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) || enabled;
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
            await Assert.That(GetKeyType(new UnregisteredDictionary())).IsEqualTo(typeof(object));
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
            var error = await Assert.That(static () => GetKeyType(new UnregisteredDictionary())).ThrowsExactly<TargetInvocationException>();
            await Assert.That(error!.InnerException).IsTypeOf<InvalidOperationException>();
            await Assert.That(error!.InnerException!.Message).Contains("XamlCollectionSchemaRegistry.Register");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Invokes the production dictionary key-type lookup.</summary>
    /// <param name="dictionary">The dictionary to inspect.</param>
    /// <returns>The discovered key type.</returns>
    private static Type GetKeyType(IDictionary dictionary)
    {
        var type = typeof(MarkupWriter).Assembly.GetType("System.Windows.Markup.Primitives.ElementPropertyBase", throwOnError: true)!;
        var method = type.GetMethod("GetDictionaryKeyType", BindingFlags.NonPublic | BindingFlags.Static)!;
        return (Type)method.Invoke(null, [dictionary])!;
    }

    /// <summary>A dictionary intentionally omitted from schema registration.</summary>
    private sealed class UnregisteredDictionary : Hashtable;
}
