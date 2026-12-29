// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the ambient value contract and the access-level type exposed by System.Xaml.</summary>
public sealed class XamlAmbientAccessTests
{
    /// <summary>Ambient property values preserve both references, including nulls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientPropertyValuePreservesItsInputs()
    {
        var schema = new XamlSchemaContext();
        var property = new XamlMember("Theme", schema.GetXamlType(typeof(object)), false);
        var value = new object();
        var ambient = new AmbientPropertyValue(property, value);

        await Assert.That(ambient.RetrievedProperty).IsSameReferenceAs(property);
        await Assert.That(ambient.Value).IsSameReferenceAs(value);
        var empty = new AmbientPropertyValue(null, null);
        await Assert.That(empty.RetrievedProperty).IsNull();
        await Assert.That(empty.Value).IsNull();
    }

    /// <summary>The ambient service keeps the two first-value and three all-value overloads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AmbientProviderExposesAllOverloads()
    {
        var provider = typeof(IAmbientProvider);
        var ceiling = typeof(IEnumerable<XamlType>);
        var properties = typeof(XamlMember[]);
        var types = typeof(XamlType[]);

        await Assert.That(provider.GetMethod(nameof(IAmbientProvider.GetFirstAmbientValue), [types])?.ReturnType).IsEqualTo(typeof(object));
        await Assert.That(provider.GetMethod(nameof(IAmbientProvider.GetFirstAmbientValue), [ceiling, properties])?.ReturnType).IsEqualTo(typeof(AmbientPropertyValue));
        await Assert.That(provider.GetMethod(nameof(IAmbientProvider.GetAllAmbientValues), [types])?.ReturnType).IsEqualTo(typeof(IEnumerable<object>));
        await Assert.That(provider.GetMethod(nameof(IAmbientProvider.GetAllAmbientValues), [ceiling, properties])?.ReturnType).IsEqualTo(typeof(IEnumerable<AmbientPropertyValue>));
        var scoped = provider.GetMethod(nameof(IAmbientProvider.GetAllAmbientValues), [ceiling, typeof(bool), ceiling, properties]);
        await Assert.That(scoped?.ReturnType).IsEqualTo(typeof(IEnumerable<AmbientPropertyValue>));
    }

    /// <summary>Resolving the forwarded type does not invoke its Windows-only operations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccessLevelIsForwardedToWindowsExtensions()
    {
        var access = typeof(IAmbientProvider).Assembly.GetType("System.Xaml.Permissions.XamlAccessLevel", throwOnError: true)!;

        await Assert.That(access.Assembly.GetName().Name).IsEqualTo("System.Windows.Extensions");
        await Assert.That(typeof(XamlObjectWriterSettings).GetProperty("AccessLevel")?.PropertyType).IsEqualTo(access);
    }
}
