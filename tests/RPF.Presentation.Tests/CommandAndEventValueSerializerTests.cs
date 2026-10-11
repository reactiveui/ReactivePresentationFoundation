// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that routed commands and routed events are discovered with their value serializers and round-trip through them.</summary>
public sealed class CommandAndEventValueSerializerTests
{
    /// <summary>The name of the custom command member.</summary>
    private const string CustomMember = "FrobnicateCommand";

    /// <summary>A routed command is serialized through the command value serializer, and so is a routed event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommandsAndEventsDeclareTheirSerializers()
    {
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(RoutedCommand))).IsNotNull();
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(RoutedCommand))!.GetType().Name).IsEqualTo("CommandValueSerializer");
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(RoutedEvent))).IsNotNull();
        await Assert.That(ValueSerializer.GetSerializerFor(typeof(RoutedEvent))!.GetType().Name).IsEqualTo("RoutedEventValueSerializer");
    }

    /// <summary>A standard command is written by name and read back, whatever the context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandardCommandIsWrittenByName()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(RoutedCommand))!;
        var context = new SerializerContext();
        await Assert.That(serializer.CanConvertToString(ApplicationCommands.Copy, context)).IsTrue();
        await Assert.That(serializer.ConvertToString(ApplicationCommands.Copy, context)).IsEqualTo("Copy");
        await Assert.That(serializer.ConvertFromString("Copy", context)).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(serializer.ConvertFromString(string.Empty, context)).IsNull();
        await Assert.That(serializer.ConvertToString(null!, context)).IsEqualTo(string.Empty);
        await Assert.That(serializer.CanConvertFromString("anything", context)).IsTrue();
    }

    /// <summary>A command that its owner holds in a public static member is written as the owner and the member name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomCommandIsWrittenAsOwnerAndMember()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(RoutedCommand))!;
        var context = new SerializerContext();
        await Assert.That(serializer.CanConvertToString(CustomCommands.FrobnicateCommand, context)).IsTrue();
        await Assert.That(serializer.ConvertToString(CustomCommands.FrobnicateCommand, context)).IsEqualTo($"{nameof(CustomCommands)}.{CustomMember}");
        await Assert.That(serializer.ConvertFromString($"{nameof(CustomCommands)}.{CustomMember}", context)).IsSameReferenceAs(CustomCommands.FrobnicateCommand);
        await Assert.That(serializer.TypeReferences(CustomCommands.FrobnicateCommand, context)).IsEquivalentTo([typeof(CustomCommands)]);
        await Assert.That(serializer.TypeReferences(ApplicationCommands.Copy, context)).IsEmpty();
    }

    /// <summary>A command that no member of its owner holds, or that has no owner, or a context without a type serializer, cannot be written.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommandsThatCannotBeNamedAreRefused()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(RoutedCommand))!;
        var orphan = new RoutedCommand("Orphan", typeof(CustomCommands));
        await Assert.That(serializer.CanConvertToString(orphan, new SerializerContext())).IsFalse();
        await Assert.That(serializer.CanConvertToString(new RoutedCommand(), new SerializerContext())).IsFalse();
        await Assert.That(serializer.CanConvertToString(CustomCommands.FrobnicateCommand, null!)).IsFalse();
        await Assert.That(serializer.CanConvertToString("text", new SerializerContext())).IsFalse();
        await Assert.That(() => serializer.ConvertToString(CustomCommands.FrobnicateCommand, null!)).Throws<InvalidOperationException>();
        await Assert.That(() => serializer.ConvertToString("text", new SerializerContext())).Throws<NotSupportedException>();
    }

    /// <summary>A routed event is written as its owner type and its name, and read back through the registered events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RoutedEventIsWrittenAsOwnerAndName()
    {
        var serializer = ValueSerializer.GetSerializerFor(typeof(RoutedEvent))!;
        var context = new SerializerContext();
        await Assert.That(serializer.CanConvertToString(Button.ClickEvent, context)).IsTrue();
        await Assert.That(serializer.CanConvertFromString("Button.Click", context)).IsTrue();
        await Assert.That(serializer.CanConvertToString(Button.ClickEvent, null!)).IsFalse();
        await Assert.That(serializer.ConvertToString(Button.ClickEvent, context)).IsEqualTo("ButtonBase.Click");
        await Assert.That(serializer.ConvertFromString("Button.Click", context)).IsSameReferenceAs(Button.ClickEvent);
        await Assert.That(serializer.ConvertFromString("ButtonBase.Click", context)).IsSameReferenceAs(Button.ClickEvent);
    }

    /// <summary>Commands that a custom owner holds.</summary>
    private static class CustomCommands
    {
        /// <summary>A command that the owner holds in a public static field.</summary>
        public static readonly RoutedCommand FrobnicateCommand = new("Frobnicate", typeof(CustomCommands));
    }

    /// <summary>Resolves types by their simple names and offers a serializer for them.</summary>
    private sealed class SerializerContext : IValueSerializerContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public ValueSerializer? GetValueSerializerFor(PropertyDescriptor descriptor) => null;

        /// <inheritdoc/>
        public ValueSerializer? GetValueSerializerFor(Type type) => type == typeof(Type) ? new TypeNameSerializer() : null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <summary>Writes a type as its simple name and reads it back.</summary>
        private sealed class TypeNameSerializer : ValueSerializer
        {
            /// <summary>The types that the serializer knows by name.</summary>
            private static readonly Type[] KnownTypes = [typeof(CustomCommands), typeof(Button), typeof(ButtonBase)];

            /// <inheritdoc/>
            public override bool CanConvertToString(object value, IValueSerializerContext? context) => value is Type;

            /// <inheritdoc/>
            public override bool CanConvertFromString(string value, IValueSerializerContext? context) => true;

            /// <inheritdoc/>
            public override string ConvertToString(object value, IValueSerializerContext? context) => ((Type)value).Name;

            /// <inheritdoc/>
            public override object ConvertFromString(string value, IValueSerializerContext? context)
            {
                foreach (var type in KnownTypes)
                {
                    if (type.Name == value)
                    {
                        return type;
                    }
                }

                throw new InvalidOperationException(value);
            }
        }
    }
}
