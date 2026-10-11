// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests the value serializer that DependencyProperty declares for converting properties to owner qualified names.</summary>
public sealed class DependencyPropertyValueSerializerTests
{
    /// <summary>The owner qualified name of the registered property.</summary>
    private const string QualifiedName = "SerializerOwner.Probe";

    /// <summary>The name of the registered property.</summary>
    private const string PropertyName = "Probe";

    /// <summary>The property whose owner qualified name is converted.</summary>
    private static readonly DependencyProperty ProbeProperty =
        DependencyProperty.Register(PropertyName, typeof(int), typeof(SerializerOwner));

    /// <summary>Verifies the property converts to the name of its owner type, a dot and its name, using the type serializer of the context.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ConvertsToTheQualifiedName()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(DependencyProperty));
        var context = new ValueSerializerFoundationTests.CallbackContext { Selected = new TypeNameSerializer() };

        await Assert.That(serializer).IsNotNull();
        await Assert.That(serializer!.CanConvertToString(ProbeProperty, context)).IsTrue();
        await Assert.That(serializer.ConvertToString(ProbeProperty, context)).IsEqualTo(QualifiedName);
        await Assert.That(serializer.TypeReferences(ProbeProperty, context)).Contains(typeof(SerializerOwner));
    }

    /// <summary>Verifies the qualified name converts back to the same property.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ConvertsBackToTheProperty()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(DependencyProperty));
        var context = new ValueSerializerFoundationTests.CallbackContext { Selected = new TypeNameSerializer() };

        // Read the field first: the static initializer that registers the property runs on first access, and the name lookup must not be that access.
        var expected = ProbeProperty;
        var converted = serializer!.ConvertFromString(QualifiedName, context);

        await Assert.That(converted).IsSameReferenceAs(expected);
    }

    /// <summary>Verifies a context without a type serializer cannot convert.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task WithoutATypeSerializerNothingConverts()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(DependencyProperty));
        var context = new ValueSerializerFoundationTests.CallbackContext();

        await Assert.That(serializer!.CanConvertToString(ProbeProperty, context)).IsFalse();
        await Assert.That(() => serializer.ConvertToString(ProbeProperty, context)).Throws<NotSupportedException>();
        await Assert.That(() => serializer.ConvertFromString(QualifiedName, context)).Throws<NotSupportedException>();
    }

    /// <summary>The owner type of the registered property.</summary>
    public sealed class SerializerOwner : DependencyObject;

    /// <summary>Writes a type as its short name and reads the owner type back.</summary>
    private sealed class TypeNameSerializer : ValueSerializer
    {
        /// <inheritdoc/>
        public override bool CanConvertToString(object? value, IValueSerializerContext? context) => value is Type;

        /// <inheritdoc/>
        public override bool CanConvertFromString(string? value, IValueSerializerContext? context) => value == nameof(SerializerOwner);

        /// <inheritdoc/>
        public override string ConvertToString(object? value, IValueSerializerContext? context) => ((Type)value!).Name;

        /// <inheritdoc/>
        public override object ConvertFromString(string? value, IValueSerializerContext? context) => typeof(SerializerOwner);
    }
}
