// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using RPF;
using RPF.ValueSerializerAot.ExternalTypes;

[assembly: XamlValueSerializerReaderOnly(typeof(ExternalReaderValue))]

namespace RPF.ValueSerializerAot.Tests;

/// <summary>Checks explicit current-attribute readers for registered-only discovery.</summary>
public sealed partial class ValueSerializerAotTests
{
    /// <summary>Readers are invoked for each discovery and can be replaced or removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitAttributeReaderPreservesCurrentResults()
    {
        const int expectedCalls = 2;
        var type = ReaderValueType();
        var selected = false;
        var calls = 0;
        await Assert.That(static () => XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(null!, static () => AttributeCollection.Empty)).Throws<ArgumentNullException>();
        await Assert.That(() => XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(null!)).Throws<ArgumentNullException>();
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(TypeSerializer));
        XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, () =>
        {
            calls++;
            return selected ? new AttributeCollection(new ValueSerializerAttribute(typeof(TypeSerializer))) : AttributeCollection.Empty;
        });
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalReaderValue))).IsNull();
            selected = true;
            await Assert.That(ValueSerializer.GetSerializerFor(type)?.GetType()).IsEqualTo(typeof(TypeSerializer));
            await Assert.That(calls).IsEqualTo(expectedCalls);
            XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, static () => AttributeCollection.Empty);
            await Assert.That(ValueSerializer.GetSerializerFor(type)).IsNull();
            XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, static () => null!);
            await Assert.That(() => ValueSerializer.GetSerializerFor(type)).Throws<InvalidOperationException>();
            XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, () =>
            {
                _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
                return AttributeCollection.Empty;
            });
            await Assert.That(ValueSerializer.GetSerializerFor(type)).IsNull();
            await Assert.That(() => ValueSerializer.GetSerializerFor(type)).Throws<InvalidOperationException>();
        }
        finally
        {
            _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
        }

        await Assert.That(() => ValueSerializer.GetSerializerFor(type)).Throws<InvalidOperationException>();
    }

    /// <summary>An explicit reader overrides ordinary discovery until it is removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitReaderCanOverrideAndRestoreReflectionFallback()
    {
        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            await Assert.That(RuntimeFeature.IsDynamicCodeSupported).IsFalse();
            return;
        }

        var type = typeof(TypeModel);
        XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, static () => AttributeCollection.Empty);
        ReflectionFallbackCacheIsolation.SetSwitch("RPF.ReflectionFallbackEnabled", true);
        AppContext.SetSwitch("RPF.ValueSerializerReflectionFallbackEnabled", true);
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(ExternalReaderValue))).IsNull();
            await Assert.That(ValueSerializer.GetSerializerFor(type)).IsNull();
            _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
            await Assert.That(ValueSerializer.GetSerializerFor(type)?.GetType()).IsEqualTo(typeof(TypeSerializer));
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch("RPF.ReflectionFallbackEnabled", false);
            AppContext.SetSwitch("RPF.ValueSerializerReflectionFallbackEnabled", false);
            _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
        }
    }

    /// <summary>Removing an explicit reader restores an existing full metadata registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingReaderRestoresRegisteredDescriptor()
    {
        var type = typeof(TypeModel);
        XamlValueSerializerRegistry.RegisterValueType(type);
        XamlValueSerializerRegistry.RegisterSerializerType(typeof(TypeSerializer));
        XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, static () => AttributeCollection.Empty);
        try
        {
            await Assert.That(ValueSerializer.GetSerializerFor(type)).IsNull();
        }
        finally
        {
            _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
        }

        await Assert.That(ValueSerializer.GetSerializerFor(type)?.GetType()).IsEqualTo(typeof(TypeSerializer));
    }

    /// <summary>Returns an external type through an indirect lookup.</summary>
    /// <returns>The value type.</returns>
    private static Type ReaderValueType() => typeof(ExternalReaderValue);
}
