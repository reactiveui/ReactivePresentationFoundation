// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml.Schema;
using RPF;

namespace RPF.XamlValueConverterNarrowAot.Tests;

/// <summary>Exercises the source-project converter descriptor with reflection fallback disabled.</summary>
public sealed class XamlValueConverterNarrowTests
{
    /// <summary>A directly named converter is generated and constructed without reflection fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedConverterIsConstructed()
    {
        await Assert.That(XamlValueConverterRegistry.ReflectionFallbackEnabled).IsFalse();
        var descriptor = new XamlValueConverter<TypeConverter>(typeof(ExampleConverter), null!);
        await Assert.That(descriptor.ConverterInstance).IsTypeOf<ExampleConverter>();
        await Assert.That(descriptor.ConverterInstance).IsSameReferenceAs(descriptor.ConverterInstance);
    }

    /// <summary>A converter preserved by the consumer generator.</summary>
    public sealed class ExampleConverter : TypeConverter;
}
