// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Interop;
using Microsoft.Win32.SafeHandles;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the text form of key and mouse gestures, the cursor names, the value serializers, and that native cursor handles are refused.</summary>
public sealed class GestureConverterTests
{
    /// <summary>The number of standard cursors.</summary>
    private const int StandardCursorCount = 28;

    /// <summary>Key gesture text parses its modifiers and key, and the key gesture converter writes it back.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyGestureTextParsesModifiersAndKey()
    {
        var converter = new KeyGestureConverter();
        var gesture = (KeyGesture)converter.ConvertFromString("Ctrl+Shift+A")!;
        await Assert.That(gesture.Key).IsEqualTo(Key.A);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Control | ModifierKeys.Shift);
        await Assert.That(converter.ConvertToString(gesture)).IsEqualTo("Ctrl+Shift+A");
    }

    /// <summary>Key gesture text ignores case, and text with no key or empty text is a gesture with the key none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyGestureTextIgnoresCaseAndAcceptsNoKey()
    {
        var converter = new KeyGestureConverter();
        var lower = (KeyGesture)converter.ConvertFromString("ctrl+a")!;
        await Assert.That(lower.Key).IsEqualTo(Key.A);

        var noKey = (KeyGesture)converter.ConvertFromString("Shift+")!;
        await Assert.That(noKey.Key).IsEqualTo(Key.None);
        await Assert.That(noKey.Modifiers).IsEqualTo(ModifierKeys.Shift);

        var empty = (KeyGesture)converter.ConvertFromString(string.Empty)!;
        await Assert.That(empty.Key).IsEqualTo(Key.None);
        await Assert.That(converter.ConvertToString(new KeyGesture(Key.None))).IsEqualTo(string.Empty);
    }

    /// <summary>Key gesture text with an unknown key, an unknown modifier, or a key with no command modifier is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyGestureTextRejectsInvalidText()
    {
        var converter = new KeyGestureConverter();
        await Assert.That(() => converter.ConvertFromString("NotAKey")).Throws<ArgumentException>();
        await Assert.That(() => converter.ConvertFromString("Bogus+A")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFromString("+A")).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFromString("A")).Throws<NotSupportedException>();
    }

    /// <summary>Mouse gesture text parses its modifiers and action, writes them back in order, and rejects an unknown action.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseGestureTextParsesAndWrites()
    {
        var converter = new MouseGestureConverter();
        var gesture = (MouseGesture)converter.ConvertFromString("Shift+LeftDoubleClick")!;
        await Assert.That(gesture.MouseAction).IsEqualTo(MouseAction.LeftDoubleClick);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Shift);

        var both = new MouseGesture(MouseAction.LeftDoubleClick, ModifierKeys.Control | ModifierKeys.Alt);
        await Assert.That(converter.ConvertToString(both)).IsEqualTo("Ctrl+Alt+LeftDoubleClick");
        await Assert.That(() => converter.ConvertFromString("Bogus")).Throws<NotSupportedException>();
    }

    /// <summary>The gesture value serializers read and write the same text as the converters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueSerializersUseTheSameText()
    {
        var keys = new KeyGestureValueSerializer();
        await Assert.That(keys.CanConvertToString(new KeyGesture(Key.A, ModifierKeys.Control), null!)).IsTrue();
        await Assert.That(keys.CanConvertToString("Ctrl+A", null!)).IsFalse();
        var key = (KeyGesture)keys.ConvertFromString("Alt+F4", null!);
        await Assert.That(key.Key).IsEqualTo(Key.F4);
        await Assert.That(keys.ConvertToString(key, null!)).IsEqualTo("Alt+F4");
        await Assert.That(() => keys.ConvertFromString("bogus", null!)).Throws<ArgumentException>();

        var mouse = new MouseGestureValueSerializer();
        await Assert.That(mouse.ConvertToString(new MouseGesture(MouseAction.WheelClick), null!)).IsEqualTo("WheelClick");
    }

    /// <summary>Cursors convert to and from their names, and an unknown or differently cased name is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorConverterUsesCursorNames()
    {
        var converter = new CursorConverter();
        await Assert.That(converter.ConvertFromString("Arrow")).IsSameReferenceAs(Cursors.Arrow);
        await Assert.That(converter.ConvertToString(Cursors.Hand)).IsEqualTo("Hand");
        await Assert.That(converter.ConvertFromString(string.Empty)).IsNull();
        await Assert.That(() => converter.ConvertFromString("arrow")).Throws<ArgumentException>();
        await Assert.That(converter.CanConvertFrom(typeof(int))).IsFalse();
    }

    /// <summary>The cursor converter lists every standard cursor, starting with none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CursorConverterListsEveryStandardCursor()
    {
        var converter = new CursorConverter();
        var values = converter.GetStandardValues(null!);
        await Assert.That(values.Count).IsEqualTo(StandardCursorCount);
        await Assert.That(values[0]).IsSameReferenceAs(Cursors.None);
        await Assert.That(converter.GetStandardValuesSupported()).IsTrue();
    }

    /// <summary>Native cursor handles are refused, and a null handle is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task NativeCursorHandlesAreNotSupported()
    {
        await Assert.That(static () => CursorInteropHelper.Create(null!)).Throws<ArgumentNullException>();

        using var handle = new SafeFileHandle(IntPtr.Zero, false);
        await Assert.That(() => CursorInteropHelper.Create(handle)).Throws<PlatformNotSupportedException>();
    }
}
