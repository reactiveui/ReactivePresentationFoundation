// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;
using System.Xaml.Schema;
using RPF;

namespace RPF.XamlCollectionSchemaFallback.Tests;

/// <summary>Checks the default WPF-compatible reflection path.</summary>
public sealed class CollectionSchemaFallbackTests
{
    /// <summary>Unregistered collections are discovered by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReflectionIsEnabledByDefault()
    {
        await Assert.That(XamlCollectionSchemaRegistry.ReflectionFallbackEnabled).IsTrue();
        var kind = XamlTypeCollectionReflector.GetKind(typeof(List<string>));
        await Assert.That(kind).IsEqualTo(XamlCollectionKind.Collection);
        await Assert.That(XamlTypeCollectionReflector.GetAddMethod(typeof(List<string>), kind)).IsNotNull();
    }
}
