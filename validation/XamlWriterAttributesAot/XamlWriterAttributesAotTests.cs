// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.XamlWriterAttributesAot.Tests;

/// <summary>Checks registered type attributes and provider lifecycle under Native AOT.</summary>
[NotInParallel]
public sealed class XamlWriterAttributesAotTests
{
    /// <summary>A type provider added after registration is observed and can be removed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredAttributesFollowCurrentProvider()
    {
        AttributeProbe.RegisterValue();
        await Assert.That(Description(typeof(AttributeProbe.AttributeValue))).IsEqualTo("original");
        var provider = TypeDescriptor.AddAttributes(typeof(AttributeProbe.AttributeValue), new DescriptionAttribute("replacement"));
        try
        {
            await Assert.That(Description(typeof(AttributeProbe.AttributeValue))).IsEqualTo("replacement");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(AttributeProbe.AttributeValue));
        }

        await Assert.That(Description(typeof(AttributeProbe.AttributeValue))).IsEqualTo("original");
        await Assert.That(AttributeProbe.GetAttributes(null).Count).IsEqualTo(0);
    }

    /// <summary>An early provider can leave BCL metadata unregistered even after registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EarlyProviderCannotUpgradeExistingMetadata()
    {
        const string Early = "early";
        var provider = TypeDescriptor.AddAttributes(typeof(AttributeProbe.EarlyAttributeValue), new DescriptionAttribute(Early));
        try
        {
            AttributeProbe.RegisterEarly();
            var ordinary = TypeDescriptor.GetAttributes(typeof(AttributeProbe.EarlyAttributeValue))[typeof(DescriptionAttribute)] as DescriptionAttribute;
            await Assert.That(ordinary?.Description).IsEqualTo(Early);
            await Assert.That(static () => AttributeProbe.GetAttributes(typeof(AttributeProbe.EarlyAttributeValue))).ThrowsExactly<InvalidOperationException>();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(AttributeProbe.EarlyAttributeValue));
        }
    }

    /// <summary>Direct TypeDescriptor registration is accepted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectTypeDescriptorRegistrationIsAccepted()
    {
        TypeDescriptor.RegisterType<AttributeProbe.DirectAttributeValue>();
        await Assert.That(Description(typeof(AttributeProbe.DirectAttributeValue))).IsEqualTo("direct");
    }

    /// <summary>Reads a type's current description.</summary>
    /// <param name="type">The described type.</param>
    /// <returns>The description.</returns>
    private static string? Description(Type type) => (AttributeProbe.GetAttributes(type)[typeof(DescriptionAttribute)] as DescriptionAttribute)?.Description;
}
