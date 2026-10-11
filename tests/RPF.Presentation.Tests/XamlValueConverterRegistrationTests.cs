// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml.Schema;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks the default XAML converter activation path.</summary>
public sealed class XamlValueConverterRegistrationTests
{
    /// <summary>Unregistered converters remain available when the default fallback is enabled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultFallbackCreatesUnregisteredConverter()
    {
        var descriptor = new XamlValueConverter<TypeConverter>(typeof(ExampleConverter), null!);
        await Assert.That(XamlValueConverterRegistry.ReflectionFallbackEnabled).IsTrue();
        await Assert.That(descriptor.ConverterInstance).IsTypeOf<ExampleConverter>();
        await Assert.That(descriptor.ConverterInstance).IsSameReferenceAs(descriptor.ConverterInstance);
    }

    /// <summary>Registration rejects a null type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegistrationRejectsNull()
    {
        await Assert.That(static () => XamlValueConverterRegistry.Register(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>An unregistered converter with a public parameterless constructor.</summary>
    public sealed class ExampleConverter : TypeConverter;
}
