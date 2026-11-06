// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using RPF.XamlArrayGeneratorAot.External;

namespace RPF.XamlArrayGeneratorAot.Tests;

/// <summary>Checks automatic typed-array registration in a source-project consumer.</summary>
public sealed class XamlArrayGeneratorAotTests
{
    /// <summary>Direct constructors and assignments register exact local and external element types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedFactoriesCreateArrays()
    {
        const int sample = 42;
        await Assert.That(XamlArrayRegistry.DynamicCodeFallbackEnabled).IsFalse();
        var external = new ExternalItem(sample);
        var reference = new ArrayExtension(typeof(ExternalItem));
        reference.AddChild(external);
        var references = (ExternalItem[])reference.ProvideValue(null!);
        await Assert.That(ReferenceEquals(references[0], external)).IsTrue();
        await Assert.That(references[0].Number).IsEqualTo(sample);

        var value = new ArrayExtension { Type = typeof(LocalValue?) };
        value.AddChild(new LocalValue(sample));
        var values = (LocalValue?[])value.ProvideValue(null!);
        await Assert.That(values[0]!.Value.Number).IsEqualTo(sample);

        var copied = new ArrayExtension(new[] { external.Number });
        var numbers = (int[])copied.ProvideValue(null!);
        await Assert.That(numbers[0]).IsEqualTo(sample);
    }

    /// <summary>An indirectly supplied, unregistered element still reports the missing factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndirectTypeRequiresRegistration()
    {
        var extension = new ArrayExtension(GetIndirectType());
        await Assert.That(() => extension.ProvideValue(null!))
            .ThrowsExactly<InvalidOperationException>()
            .WithMessage($"Type '{typeof(UnregisteredItem)}' needs RPF.XamlArrayRegistration<T>.Register() before registered-only XAML array creation.");
    }

    /// <summary>Supplies a type through a method rather than a direct constructor argument.</summary>
    /// <returns>The intentionally undiscovered element type.</returns>
    private static Type GetIndirectType() => typeof(UnregisteredItem);
}
