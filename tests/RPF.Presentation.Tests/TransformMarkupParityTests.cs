// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.Converters;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical transform markup discovery, culture and serialization eligibility.</summary>
public sealed class TransformMarkupParityTests
{
    /// <summary>A matrix with fractional coefficients and nonzero offsets.</summary>
    private const string MatrixText = "1.25,2.5,3.75,4.5,5.25,6.5";

    /// <summary>Descriptor metadata locates working canonical converter and serializer implementations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataAndActualRoundtripsPreserveMatrix()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Transform));
        var serializer = ValueSerializer.GetSerializerFor(typeof(Transform))!;
        var transform = (Transform)converter.ConvertFromInvariantString(MatrixText)!;
        await Assert.That(converter.GetType()).IsEqualTo(typeof(TransformConverter));
        await Assert.That(serializer.GetType()).IsEqualTo(typeof(TransformValueSerializer));
        await Assert.That(converter.ConvertToInvariantString(transform)).IsEqualTo(MatrixText);
        await Assert.That(serializer.ConvertToString(transform, null!)).IsEqualTo(MatrixText);
        await Assert.That(((Transform)serializer.ConvertFromString(MatrixText, null!)).Value).IsEqualTo(transform.Value);
        await Assert.That(TypeDescriptor.GetConverter(typeof(MatrixTransform)).GetType()).IsEqualTo(typeof(TransformConverter));
    }

    /// <summary>Parsing ignores supplied culture while output honors the provider and serializer stays invariant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CultureAndFormatReachTheMatrixFormatter()
    {
        var converter = new TransformConverter();
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var transform = (Transform)converter.ConvertFrom(null!, culture, MatrixText);
        var expected = transform.Value.ToString(culture);
        await Assert.That(converter.ConvertTo(null!, culture, transform, typeof(string))).IsEqualTo(expected);
        await Assert.That(transform.ToString(culture)).IsEqualTo(expected);
        await Assert.That(((IFormattable)transform).ToString("F2", culture)).IsEqualTo(((IFormattable)transform.Value).ToString("F2", culture));
        await Assert.That(new TransformValueSerializer().ConvertToString(transform, null!)).IsEqualTo(MatrixText);
    }

    /// <summary>Freezable matrix markup remains available after freezing and identity is a usable frozen value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenAndIdentityValuesRemainSerializable()
    {
        var transform = Transform.Parse(MatrixText);
        transform.Freeze();
        var serializer = new TransformValueSerializer();
        await Assert.That(serializer.CanConvertToString(transform, null!)).IsTrue();
        await Assert.That(serializer.ConvertToString(transform, null!)).IsEqualTo(MatrixText);
        await Assert.That(Transform.Identity.IsFrozen).IsTrue();
        await Assert.That(serializer.ConvertToString(Transform.Identity, null!)).IsEqualTo("Identity");
        await Assert.That(((Transform)serializer.ConvertFromString("Identity", null!)).Value.IsIdentity).IsTrue();
    }

    /// <summary>Only a freezable MatrixTransform can be serialized completely as matrix text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Globalization", "CA1305", Justification = "Tests WPF's parameterless ToString overload intentionally.")]
    public async Task StructuredAndAnimatedTransformsRejectLossySerialization()
    {
        var converter = new TransformConverter();
        var serializer = new TransformValueSerializer();
        foreach (var transform in new Transform[] { new TranslateTransform(), new ScaleTransform(), new RotateTransform(), new SkewTransform(), new TransformGroup() })
        {
            await Assert.That(serializer.CanConvertToString(transform, null!)).IsFalse();
            await Assert.That(converter.CanConvertTo(new ConversionContext(transform), typeof(string))).IsFalse();
            await Assert.That(() => serializer.ConvertToString(transform, null!)).Throws<NotSupportedException>();
            await Assert.That(() => converter.ConvertTo(new ConversionContext(transform), CultureInfo.InvariantCulture, transform, typeof(string))).Throws<NotSupportedException>();
            await Assert.That(transform.ToString()).IsEqualTo(transform.GetType().FullName);
        }

        var animated = new MatrixTransform();
        animated.BeginAnimation(MatrixTransform.MatrixProperty, new System.Windows.Media.Animation.MatrixAnimationUsingKeyFrames());
        await Assert.That(animated.HasAnimatedProperties).IsTrue();
        await Assert.That(serializer.CanConvertToString(animated, null!)).IsFalse();
        await Assert.That(converter.CanConvertTo(new ConversionContext(animated), typeof(string))).IsFalse();
        await Assert.That(converter.ConvertToInvariantString(animated)).IsEqualTo(animated.GetType().FullName);
    }

    /// <summary>Context and unsupported values follow the TypeConverter and ValueSerializer fallback contracts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContextNullsAndUnsupportedInputsFollowCanonicalFallbacks()
    {
        var converter = new TransformConverter();
        var serializer = new TransformValueSerializer();
        await Assert.That(converter.CanConvertTo(null!, typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(new ConversionContext(null), typeof(string))).IsTrue();
        await Assert.That(converter.CanConvertTo(new ConversionContext(Transform.Identity), typeof(string))).IsTrue();
        await Assert.That(() => converter.CanConvertTo(new ConversionContext(new()), typeof(string))).Throws<ArgumentException>();
        await Assert.That(() => converter.ConvertFrom(null!, CultureInfo.InvariantCulture, null!)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(new())).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertTo(Transform.Identity, typeof(int))).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertTo(Transform.Identity, null!)).Throws<ArgumentNullException>();
        await Assert.That(serializer.CanConvertFromString(null!, null!)).IsTrue();
        await Assert.That(serializer.CanConvertToString(null!, null!)).IsFalse();
        await Assert.That(() => serializer.ConvertFromString(null!, null!)).Throws<NotSupportedException>();
        await Assert.That(() => serializer.ConvertToString(new(), null!)).Throws<NotSupportedException>();
    }

    /// <summary>Supplies the instance consulted by serialization-aware converter calls.</summary>
    /// <param name="instance">The serialization instance.</param>
    private sealed class ConversionContext(object? instance) : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => instance;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
