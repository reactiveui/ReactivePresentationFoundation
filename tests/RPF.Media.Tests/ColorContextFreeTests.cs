// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace RPF.Media.Tests;

/// <summary>Checks profile access on colors created without a profile.</summary>
public sealed class ColorContextFreeTests
{
    /// <summary>The exact WPF English diagnostic for a color without a profile.</summary>
    private const string MissingContextMessage = "Color context is null.";

    /// <summary>The profile access members have the canonical public instance signatures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfileAccessHasCanonicalPublicSignatures()
    {
        var property = typeof(Color).GetProperty(nameof(Color.ColorContext));
        var method = typeof(Color).GetMethod(nameof(Color.GetNativeColorValues), Type.EmptyTypes);
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(ColorContext));
        await Assert.That(property.CanRead).IsTrue();
        await Assert.That(property.CanWrite).IsFalse();
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.GetMethod.IsStatic).IsFalse();
        await Assert.That(property.GetMethod.IsDefined(typeof(IsReadOnlyAttribute), false)).IsFalse();
        await Assert.That(method).IsNotNull();
        await Assert.That(method!.ReturnType).IsEqualTo(typeof(float[]));
        await Assert.That(method.IsPublic).IsTrue();
        await Assert.That(method.IsStatic).IsFalse();
        await Assert.That(method.IsDefined(typeof(IsReadOnlyAttribute), false)).IsFalse();
    }

    /// <summary>Colors constructed without ICC profiles expose no native channel array.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryColorsHaveNoContextOrNativeValues()
    {
        const byte red = 128;
        const byte green = 64;
        const byte blue = 32;
        Color linear = Color.FromScRgb(1, 0, 1, 0);
        Color copied = linear;
        copied.Clamp();
        Color[] colors =
        [
            default,
            Color.FromArgb(byte.MaxValue, red, green, blue),
            Color.FromRgb(red, green, blue),
            linear,
            copied,
            linear + copied,
            (Color)ColorConverter.ConvertFromString("Red"),
        ];

        foreach (Color color in colors)
        {
            await Assert.That(color.ColorContext).IsNull();
            var exception = await Assert.That(color.GetNativeColorValues).ThrowsExactly<InvalidOperationException>();
            await Assert.That(exception!.Message).IsEqualTo(MissingContextMessage);
        }
    }
}
