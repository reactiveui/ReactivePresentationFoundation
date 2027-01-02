// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Validation.XamlAttributeTypeNameAot;

/// <summary>Checks exact registered metadata type-name lookup without reflection.</summary>
public sealed class RegistryTests
{
    /// <summary>Lookups preserve context, case, deliberate misses and duplicate registration behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredResultsAreExactAndStable()
    {
        const string Name = "Example.AttributeConverter";
        var context = typeof(RegistryTests).Assembly;
        var otherContext = typeof(string).Assembly;
        XamlAttributeTypeNameRegistry.Register(Name, context, typeof(RegistryTests));
        XamlAttributeTypeNameRegistry.Register(Name, context, typeof(RegistryTests));
        XamlAttributeTypeNameRegistry.Register(Name, otherContext, typeof(string));
        XamlAttributeTypeNameRegistry.Register(Name, null, null);
        await Assert.That(XamlAttributeTypeNameRegistry.ReflectionFallbackEnabled).IsFalse();
        await Assert.That(XamlAttributeTypeNameRegistry.ResolveRegistered(Name, context)).IsEqualTo(typeof(RegistryTests));
        await Assert.That(XamlAttributeTypeNameRegistry.ResolveRegistered(Name, otherContext)).IsEqualTo(typeof(string));
        await Assert.That(XamlAttributeTypeNameRegistry.Resolve(Name)).IsNull();
        await Assert.That(XamlAttributeTypeNameRegistry.Resolve(string.Empty)).IsNull();
        await Assert.That(() => XamlAttributeTypeNameRegistry.ResolveRegistered("example.AttributeConverter", context)).Throws<InvalidOperationException>();
        await Assert.That(() => XamlAttributeTypeNameRegistry.Register(Name, context, typeof(string))).Throws<InvalidOperationException>();
        await Assert.That(static () => XamlAttributeTypeNameRegistry.Register(Name, null, typeof(string))).Throws<InvalidOperationException>();
        await Assert.That(static () => XamlAttributeTypeNameRegistry.Register(null!, (Assembly?)null, null)).Throws<ArgumentNullException>();
    }
}
