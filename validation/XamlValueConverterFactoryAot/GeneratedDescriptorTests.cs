// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml.Schema;
using RPF;

namespace RPF.XamlValueConverterFactoryAot.Tests;

/// <summary>Checks generated registration with source-linked converter activation.</summary>
public sealed class GeneratedDescriptorTests
{
    /// <summary>The generator registers an exact converter named in descriptor construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectConverterIsRegistered()
    {
        await Assert.That(XamlValueConverterRegistry.ReflectionFallbackEnabled).IsFalse();
        var descriptor = new XamlValueConverter<TypeConverter>(typeof(GeneratedConverter), null!);
        await Assert.That(descriptor.ConverterInstance).IsTypeOf<GeneratedConverter>();
    }

    /// <summary>A converter discovered from a direct type argument.</summary>
    public sealed class GeneratedConverter : TypeConverter;
}
