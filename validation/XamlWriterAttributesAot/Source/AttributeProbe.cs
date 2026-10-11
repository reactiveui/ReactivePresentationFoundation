// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.XamlWriterAttributesAot.Tests;

/// <summary>Exposes source-linked type-attribute discovery to the native fixture.</summary>
public static class AttributeProbe
{
    /// <summary>Registers the ordinary test type.</summary>
    public static void RegisterValue() => RuntimeTypeRegistration<AttributeValue>.RegisterConverter();

    /// <summary>Registers the type whose provider was installed earlier.</summary>
    public static void RegisterEarly() => RuntimeTypeRegistration<EarlyAttributeValue>.RegisterConverter();

    /// <summary>Gets attributes through the production helper.</summary>
    /// <param name="type">The described type, or null.</param>
    /// <returns>The current attributes.</returns>
    public static AttributeCollection GetAttributes(Type? type) => XamlWriterAttributeRegistry.GetAttributesForType(type);

    /// <summary>Supplies an ordinary type attribute.</summary>
    [Description("original")]
    public sealed class AttributeValue
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Supplies a type whose provider is installed before registration.</summary>
    public sealed class EarlyAttributeValue
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Supplies a type registered directly with TypeDescriptor.</summary>
    [Description("direct")]
    public sealed class DirectAttributeValue
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }
}
