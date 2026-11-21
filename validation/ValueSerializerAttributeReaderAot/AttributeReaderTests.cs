// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using RPF;

#if !RPF_TEST_NO_READER_MARKER
[assembly: XamlValueSerializerReaderOnly(typeof(Type))]
#endif

namespace RPF.ValueSerializerAttributeReaderAot.Tests;

/// <summary>Exercises the source-linked attribute reader under strict Native AOT.</summary>
public sealed class AttributeReaderTests
{
    /// <summary>A reader for System.Type can return live attributes without preserving its full reflection surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderReturnsLiveMetadataAndCanBeRemovedReentrantly()
    {
        await Assert.That(static () => ValueSerializer.GetSerializerFor(typeof(Type))).Throws<InvalidOperationException>();
        _ = ValueSerializer.GetSerializerFor(typeof(OrdinaryValue));
        await Assert.That(XamlValueSerializerRegistry.GetValueType(typeof(OrdinaryValue))).IsEqualTo(typeof(OrdinaryValue));
        var type = typeof(Type);
        var description = "first";
        XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, () => new AttributeCollection(new DescriptionAttribute(description)));
        try
        {
            await Assert.That((XamlValueSerializerRegistry.GetValueAttributes(type)[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("first");
            await Assert.That(ValueSerializer.GetSerializerFor(typeof(Type))).IsNotNull();
            description = "second";
            await Assert.That((XamlValueSerializerRegistry.GetValueAttributes(type)[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("second");
            XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, () =>
            {
                _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
                return AttributeCollection.Empty;
            });
            await Assert.That(XamlValueSerializerRegistry.GetValueAttributes(type).Count).IsEqualTo(0);
            await Assert.That(() => XamlValueSerializerRegistry.GetValueAttributes(type)).Throws<InvalidOperationException>();
        }
        finally
        {
            _ = XamlValueSerializerRegistry.UnregisterValueTypeAttributeReader(type);
        }
    }

    /// <summary>A normally generated value type used to check that unrelated registrations remain.</summary>
    public sealed class OrdinaryValue
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }
}
