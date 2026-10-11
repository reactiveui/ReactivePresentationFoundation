// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the gesture converters read and write text through the key, modifier and mouse action converters as the framework does.</summary>
public sealed class GestureConverterParityTests
{
    /// <summary>Text that has a modifier and no key.</summary>
    private const string ControlPlus = "Ctrl+";

    /// <summary>The key gesture text that spells out every modifier.</summary>
    private const string AllModifiersText = "Ctrl+Alt+Windows+Shift+F5";

    /// <summary>A value that no converter recognizes.</summary>
    private static readonly object Plain = new();

    /// <summary>Both spellings of the windows modifier read as the same modifier.</summary>
    /// <param name="text">The gesture text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Win+A")]
    [Arguments("Windows+A")]
    [Arguments("win+a")]
    public async Task WindowsModifierHasTwoSpellings(string text)
    {
        var gesture = (KeyGesture)new KeyGestureConverter().ConvertFromString(text)!;
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Windows);
        await Assert.That(gesture.Key).IsEqualTo(Key.A);
    }

    /// <summary>Mouse gesture text accepts the short windows modifier too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseGestureAcceptsTheShortWindowsModifier()
    {
        var gesture = (MouseGesture)new MouseGestureConverter().ConvertFromString("Win+Ctrl+LeftClick")!;
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Windows | ModifierKeys.Control);
        await Assert.That(gesture.MouseAction).IsEqualTo(MouseAction.LeftClick);
    }

    /// <summary>Modifiers are written as control, alt, windows and shift, in that order, whichever order they were read in.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ModifiersAreWrittenInTheCanonicalOrder()
    {
        var key = new KeyGestureConverter();
        var gesture = (KeyGesture)key.ConvertFromString("Shift+Windows+Alt+Ctrl+F5")!;
        await Assert.That(key.ConvertToString(gesture)).IsEqualTo(AllModifiersText);

        var mouse = new MouseGestureConverter();
        var mouseGesture = new MouseGesture(MouseAction.RightClick, ModifierKeys.Shift | ModifierKeys.Windows | ModifierKeys.Alt | ModifierKeys.Control);
        await Assert.That(mouse.ConvertToString(mouseGesture)).IsEqualTo("Ctrl+Alt+Windows+Shift+RightClick");
    }

    /// <summary>A mouse action given as a number is not an action, in a mouse gesture and on its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumericMouseActionTextIsRejected()
    {
        var mouse = new MouseGestureConverter();
        await Assert.That(() => mouse.ConvertFromString("5")).Throws<NotSupportedException>();
        await Assert.That(() => mouse.ConvertFromString("Ctrl+1")).Throws<NotSupportedException>();
        await Assert.That(static () => new MouseActionConverter().ConvertFromString("2")).Throws<NotSupportedException>();
    }

    /// <summary>Unknown text raises the exception type of the converter that reads that part of the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownTextRaisesTheExceptionOfTheConverterThatReadsIt()
    {
        var key = new KeyGestureConverter();
        var mouse = new MouseGestureConverter();
        await Assert.That(() => key.ConvertFromString("Ctrl+NoSuchKey")).Throws<ArgumentException>();
        await Assert.That(() => key.ConvertFromString("Hyper+A")).Throws<NotSupportedException>();
        await Assert.That(() => mouse.ConvertFromString("Hyper+LeftClick")).Throws<NotSupportedException>();
        await Assert.That(() => mouse.ConvertFromString("Ctrl+Tap")).Throws<NotSupportedException>();
        await Assert.That(() => key.ConvertFrom(Plain)).Throws<NotSupportedException>();
        await Assert.That(() => mouse.ConvertFrom(Plain)).Throws<NotSupportedException>();
    }

    /// <summary>The text is split at the last plus sign, so that text such as Ctrl+ has modifiers and no key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextIsSplitAtTheLastPlusSign()
    {
        var key = new KeyGestureConverter();
        var noKey = (KeyGesture)key.ConvertFromString(ControlPlus)!;
        await Assert.That(noKey.Key).IsEqualTo(Key.None);
        await Assert.That(noKey.Modifiers).IsEqualTo(ModifierKeys.Control);

        var plus = (KeyGesture)key.ConvertFromString("Ctrl+Plus")!;
        await Assert.That(plus.Key).IsEqualTo(Key.OemPlus);

        var mouse = new MouseGestureConverter();
        var noAction = (MouseGesture)mouse.ConvertFromString(ControlPlus)!;
        await Assert.That(noAction.MouseAction).IsEqualTo(MouseAction.None);
        await Assert.That(noAction.Modifiers).IsEqualTo(ModifierKeys.Control);
        await Assert.That(mouse.ConvertToString(noAction)).IsEqualTo(ControlPlus);
    }

    /// <summary>A display string after a comma is read and written with the gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayStringFollowsTheGestureAfterAComma()
    {
        var key = new KeyGestureConverter();
        var gesture = (KeyGesture)key.ConvertFromString("Ctrl+A, Select all")!;
        await Assert.That(gesture.DisplayString).IsEqualTo("Select all");
        await Assert.That(key.ConvertToString(gesture)).IsEqualTo("Ctrl+A,Select all");
        await Assert.That(gesture.GetDisplayStringForCulture(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo("Select all");
    }

    /// <summary>Only text converts to a gesture, and a gesture converts only to text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterCapabilitiesAreText()
    {
        TypeConverter[] converters = [new KeyGestureConverter(), new MouseGestureConverter()];
        foreach (var converter in converters)
        {
            await Assert.That(converter.CanConvertFrom(typeof(string))).IsTrue();
            await Assert.That(converter.CanConvertFrom(typeof(InstanceDescriptor))).IsFalse();
            await Assert.That(converter.CanConvertFrom(typeof(int))).IsFalse();
            await Assert.That(converter.CanConvertTo(typeof(InstanceDescriptor))).IsFalse();
        }
    }

    /// <summary>A gesture converts to text for serialization only when the context carries a defined gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertToNeedsTheGestureInTheContext()
    {
        var key = new KeyGestureConverter();
        var mouse = new MouseGestureConverter();
        var keyGesture = new KeyGesture(Key.A, ModifierKeys.Control);
        var mouseGesture = new MouseGesture(MouseAction.LeftClick);
        await Assert.That(key.CanConvertTo(typeof(string))).IsFalse();
        await Assert.That(key.CanConvertTo(new InstanceContext(keyGesture), typeof(string))).IsTrue();
        await Assert.That(key.CanConvertTo(new InstanceContext(mouseGesture), typeof(string))).IsFalse();
        await Assert.That(key.CanConvertTo(new InstanceContext(keyGesture), typeof(int))).IsFalse();
        await Assert.That(mouse.CanConvertTo(typeof(string))).IsFalse();
        await Assert.That(mouse.CanConvertTo(new InstanceContext(mouseGesture), typeof(string))).IsTrue();
        await Assert.That(mouse.CanConvertTo(new InstanceContext(keyGesture), typeof(string))).IsFalse();
    }

    /// <summary>A null gesture is the empty text, and another value or destination is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertToHandlesNullAndRefusesOtherValues()
    {
        var key = new KeyGestureConverter();
        var mouse = new MouseGestureConverter();
        await Assert.That(key.ConvertTo(null, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(mouse.ConvertTo(null, typeof(string))).IsEqualTo(string.Empty);
        await Assert.That(() => key.ConvertTo(new MouseGesture(), typeof(string))).Throws<NotSupportedException>();
        await Assert.That(() => mouse.ConvertTo(new KeyGesture(Key.F1), typeof(string))).Throws<NotSupportedException>();
        await Assert.That(() => key.ConvertTo(new KeyGesture(Key.F1), typeof(int))).Throws<NotSupportedException>();
    }

    /// <summary>The value serializers apply the same limits as the converters and write the invariant text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueSerializersFollowTheConverters()
    {
        var keys = new KeyGestureValueSerializer();
        var mouse = new MouseGestureValueSerializer();
        var shortcut = (KeyGesture)keys.ConvertFromString("Win+Shift+F5", null!);
        await Assert.That(shortcut.Modifiers).IsEqualTo(ModifierKeys.Windows | ModifierKeys.Shift);
        await Assert.That(keys.ConvertToString(shortcut, null!)).IsEqualTo("Windows+Shift+F5");
        await Assert.That(keys.CanConvertToString(new MouseGesture(), null!)).IsFalse();
        var click = (MouseGesture)mouse.ConvertFromString("Win+LeftClick", null!);
        await Assert.That(mouse.ConvertToString(click, null!)).IsEqualTo("Windows+LeftClick");
        await Assert.That(mouse.CanConvertToString(click, null!)).IsTrue();
        await Assert.That(mouse.CanConvertToString(shortcut, null!)).IsFalse();
        await Assert.That(() => mouse.ConvertFromString("5", null!)).Throws<NotSupportedException>();
    }

    /// <summary>Supplies the instance that a converter is asked to write.</summary>
    /// <param name="instance">The instance.</param>
    private sealed class InstanceContext(object instance) : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance { get; } = instance;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }
}
