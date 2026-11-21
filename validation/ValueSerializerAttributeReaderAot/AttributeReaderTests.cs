// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using RPF;

namespace RPF.ValueSerializerAttributeReaderAot.Tests;

/// <summary>Exercises the source-linked attribute reader under strict Native AOT.</summary>
public sealed class AttributeReaderTests
{
    /// <summary>A reader for System.Type can return live attributes without preserving its full reflection surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderReturnsLiveMetadataAndCanBeRemovedReentrantly()
    {
        var type = typeof(Type);
        var description = "first";
        XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(type, () => new AttributeCollection(new DescriptionAttribute(description)));
        try
        {
            await Assert.That((XamlValueSerializerRegistry.GetValueAttributes(type)[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description).IsEqualTo("first");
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
}
