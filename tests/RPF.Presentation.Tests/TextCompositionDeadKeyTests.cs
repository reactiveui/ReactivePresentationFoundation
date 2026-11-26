// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the dead key compositions and the Alt-numpad entry of the text composition manager, as WPF raises them.</summary>
[NotInParallel]
public sealed class TextCompositionDeadKeyTests
{
    /// <summary>The spacing acute accent that a dead key reports.</summary>
    private const string Acute = "´";

    /// <summary>The character that the acute accent and the letter e make.</summary>
    private const string EAcute = "é";

    /// <summary>The composition events of a dead key followed by a character, in the order of WPF.</summary>
    private const string DeadKeyEvents = "PreviewTextInputStart,TextInputStart,PreviewTextInputUpdate,TextInputUpdate,PreviewTextInput,TextInput";

    /// <summary>A dead key starts a composition that the next character completes with the composed text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeadKeyComposesWithTheNextCharacter()
    {
        var border = new Border();
        var log = new List<string>();
        var texts = new List<string>();
        using var subscription = Observe(border, log, texts);

        var first = TextInputReports.ProcessText(border, Acute, false, false, true);
        var pending = TextInputReports.HasDeadKeyComposition;
        var second = TextInputReports.ProcessText(border, EAcute, false, false, false);

        await Assert.That(first).IsTrue();
        await Assert.That(pending).IsTrue();
        await Assert.That(second).IsTrue();
        await Assert.That(TextInputReports.HasDeadKeyComposition).IsFalse();
        await Assert.That(string.Join(",", log)).IsEqualTo(DeadKeyEvents);
        await Assert.That(texts[^1]).IsEqualTo(EAcute);
    }

    /// <summary>A control character after a dead key ends the composition without text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlCharacterAfterADeadKeyCompletesWithoutText()
    {
        var border = new Border();
        var log = new List<string>();
        var texts = new List<string>();
        using var subscription = Observe(border, log, texts);

        _ = TextInputReports.ProcessText(border, Acute, false, false, true);
        _ = TextInputReports.ProcessText(border, "\b", false, true, false);

        await Assert.That(string.Join(",", log)).IsEqualTo(DeadKeyEvents);
        await Assert.That(texts[^1]).IsEqualTo(string.Empty);
    }

    /// <summary>Completing a pending dead key composition raises the text input with no text, as WPF does when the focus leaves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompletingTheDeadKeyCompositionRaisesEmptyText()
    {
        var border = new Border();
        var log = new List<string>();
        var texts = new List<string>();
        using var subscription = Observe(border, log, texts);

        _ = TextInputReports.ProcessText(border, Acute, false, false, true);
        TextInputReports.CompleteDeadKeyComposition();

        await Assert.That(TextInputReports.HasDeadKeyComposition).IsFalse();
        await Assert.That(string.Join(",", log)).IsEqualTo(DeadKeyEvents);
        await Assert.That(texts[^1]).IsEqualTo(string.Empty);
    }

    /// <summary>A character without a dead key is not consumed, so the host raises its text input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainCharacterIsNotConsumed() =>
        await Assert.That(TextInputReports.ProcessText(new Border(), "a", false, false, false)).IsFalse();

    /// <summary>The key that follows a dead key is reported as a dead character processed key and keeps its identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyAfterADeadKeyIsReportedAsDeadCharProcessed()
    {
        var border = new Border();
        Key reported = Key.None;
        Key real = Key.None;
        KeyEventHandler handler = (_, e) =>
        {
            reported = e.Key;
            real = e.DeadCharProcessedKey;
        };
        border.AddHandler(Keyboard.PreviewKeyDownEvent, handler);
        _ = TextInputReports.ProcessText(border, Acute, false, false, true);

        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.E) { RoutedEvent = Keyboard.PreviewKeyDownEvent, Source = border });
        TextInputReports.CompleteDeadKeyComposition();

        await Assert.That(reported).IsEqualTo(Key.DeadCharProcessed);
        await Assert.That(real).IsEqualTo(Key.E);
    }

    /// <summary>Alt and the digits of the numeric keypad enter a character of the default code page, which the character report completes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltNumpadEntersACharacterOfTheDefaultCodePage()
    {
        var border = new Border();
        var log = new List<string>();
        var texts = new List<string>();
        var keyLog = new List<string>();
        using var subscription = Observe(border, log, texts);
        using var enabled = new AltNumpadScope(true, false);
        border.AddHandler(Keyboard.KeyDownEvent, new KeyEventHandler((_, e) => keyLog.Add(e.Key.ToString())));

        PressAlt(border);
        PressKeypad(border, Key.NumPad0, Key.NumPad2, Key.NumPad3, Key.NumPad3);
        ReleaseAlt(border);
        var consumed = TextInputReports.ProcessText(border, EAcute, false, false, false);

        await Assert.That(consumed).IsTrue();
        await Assert.That(string.Join(",", log)).IsEqualTo(
            "PreviewTextInputStart,TextInputStart,PreviewTextInputUpdate,TextInputUpdate,PreviewTextInputUpdate,TextInputUpdate," +
            "PreviewTextInputUpdate,TextInputUpdate,PreviewTextInput,TextInput");
        await Assert.That(texts[^1]).IsEqualTo(EAcute);
        await Assert.That(keyLog.Contains("NumPad2")).IsFalse();
    }

    /// <summary>Alt and the digits of the numeric keypad enter a character of the OEM code page, as the keyboard driver of Windows does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltNumpadEntersACharacterOfTheOemCodePage()
    {
        var border = new Border();
        var texts = new List<string>();
        using var subscription = Observe(border, [], texts);
        using var enabled = new AltNumpadScope(true, false);

        PressAlt(border);
        PressKeypad(border, Key.NumPad1, Key.NumPad3, Key.NumPad0);
        ReleaseAlt(border);
        _ = TextInputReports.ProcessText(border, EAcute, false, false, false);

        await Assert.That(texts[^1]).IsEqualTo(EAcute);
    }

    /// <summary>Hexadecimal entry takes digits and the letters A to F after the plus key when it is enabled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltNumpadEntersAHexadecimalUnicodeValue()
    {
        var border = new Border();
        var texts = new List<string>();
        using var subscription = Observe(border, [], texts);
        using var enabled = new AltNumpadScope(true, true);

        PressAlt(border);
        PressKeypad(border, Key.Add, Key.E, Key.D9);
        ReleaseAlt(border);
        _ = TextInputReports.ProcessText(border, EAcute, false, false, false);

        await Assert.That(texts[^1]).IsEqualTo(EAcute);
    }

    /// <summary>A character that differs from the entry cancels the composition and is processed on its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltNumpadEntryThatTheReportContradictsIsCancelled()
    {
        var border = new Border();
        var texts = new List<string>();
        using var subscription = Observe(border, [], texts);
        using var enabled = new AltNumpadScope(true, false);

        PressAlt(border);
        PressKeypad(border, Key.NumPad0, Key.NumPad2, Key.NumPad3, Key.NumPad3);
        ReleaseAlt(border);
        var consumed = TextInputReports.ProcessText(border, "x", false, false, false);

        await Assert.That(consumed).IsFalse();
        await Assert.That(texts[^1]).IsEqualTo(string.Empty);
    }

    /// <summary>A key that is not on the numeric keypad ends the entry and completes its composition without text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherKeyEndsTheAltNumpadEntry()
    {
        var border = new Border();
        var log = new List<string>();
        var texts = new List<string>();
        using var subscription = Observe(border, log, texts);
        using var enabled = new AltNumpadScope(true, false);

        PressAlt(border);
        PressKeypad(border, Key.NumPad1);
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.A, ModifierKeys.Alt) { RoutedEvent = Keyboard.KeyDownEvent, Source = border });
        ReleaseAlt(border);

        await Assert.That(texts[^1]).IsEqualTo(string.Empty);
        await Assert.That(log[^1]).IsEqualTo("TextInput");
    }

    /// <summary>The numeric keypad enters nothing while the Alt-numpad entry is off, which is the default outside Windows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltNumpadDoesNothingWhenItIsOff()
    {
        var border = new Border();
        var log = new List<string>();
        var keyLog = new List<string>();
        using var subscription = Observe(border, log, []);
        using var enabled = new AltNumpadScope(false, false);
        border.AddHandler(Keyboard.KeyDownEvent, new KeyEventHandler((_, e) => keyLog.Add(e.Key.ToString())));

        PressAlt(border);
        PressKeypad(border, Key.NumPad1);
        ReleaseAlt(border);

        await Assert.That(log.Count).IsEqualTo(0);
        await Assert.That(keyLog.Contains("NumPad1")).IsTrue();
    }

    /// <summary>Presses the left Alt key.</summary>
    /// <param name="target">The element that receives the key.</param>
    private static void PressAlt(IInputElement target) =>
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.LeftAlt, ModifierKeys.Alt) { RoutedEvent = Keyboard.KeyDownEvent, Source = target });

    /// <summary>Releases the left Alt key.</summary>
    /// <param name="target">The element that receives the key.</param>
    private static void ReleaseAlt(IInputElement target) =>
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.LeftAlt) { RoutedEvent = Keyboard.KeyUpEvent, Source = target });

    /// <summary>Presses keys of the numeric keypad while Alt is held.</summary>
    /// <param name="target">The element that receives the keys.</param>
    /// <param name="keys">The keys to press.</param>
    private static void PressKeypad(IInputElement target, params Key[] keys)
    {
        foreach (var key in keys)
        {
            _ = InputManager.Current.ProcessInput(new KeyEventArgs(key, ModifierKeys.Alt) { RoutedEvent = Keyboard.KeyDownEvent, Source = target });
        }
    }

    /// <summary>Logs the composition events of an element and the text that each text input event carries.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="log">The list that receives the event names.</param>
    /// <param name="texts">The list that receives the text of the text input events.</param>
    /// <returns>The scope that removes the handlers.</returns>
    private static Observation Observe(Border element, List<string> log, List<string> texts) => new(element, log, texts);

    /// <summary>Sets the Alt-numpad switches for one test and restores them.</summary>
    private sealed class AltNumpadScope : IDisposable
    {
        /// <summary>The previous Alt-numpad switch.</summary>
        private readonly bool _altNumpad = TextInputReports.IsAltNumpadEnabled;

        /// <summary>The previous hexadecimal switch.</summary>
        private readonly bool _hex = TextInputReports.IsHexNumpadEnabled;

        /// <summary>Initializes a new instance of the <see cref="AltNumpadScope"/> class.</summary>
        /// <param name="altNumpad">Whether the Alt-numpad entry is on.</param>
        /// <param name="hex">Whether hexadecimal entry is on.</param>
        public AltNumpadScope(bool altNumpad, bool hex)
        {
            TextInputReports.IsAltNumpadEnabled = altNumpad;
            TextInputReports.IsHexNumpadEnabled = hex;
        }

        /// <summary>Restores the switches.</summary>
        public void Dispose()
        {
            TextInputReports.IsAltNumpadEnabled = _altNumpad;
            TextInputReports.IsHexNumpadEnabled = _hex;
        }
    }

    /// <summary>Holds the handlers that log the composition events of an element until it is disposed.</summary>
    private sealed class Observation : IDisposable
    {
        /// <summary>The observed element.</summary>
        private readonly Border _element;

        /// <summary>The handler that records the name of each event.</summary>
        private readonly TextCompositionEventHandler _handler;

        /// <summary>Initializes a new instance of the <see cref="Observation"/> class.</summary>
        /// <param name="element">The element to observe.</param>
        /// <param name="log">The list that receives the event names.</param>
        /// <param name="texts">The list that receives the text of the text input events.</param>
        public Observation(Border element, List<string> log, List<string> texts)
        {
            _element = element;
            _handler = (_, e) =>
            {
                log.Add(e.RoutedEvent.Name);
                if (!ReferenceEquals(e.RoutedEvent, TextCompositionManager.TextInputEvent))
                {
                    return;
                }

                texts.Add(e.Text);
            };
            AddHandlers();
        }

        /// <summary>Removes the handlers.</summary>
        public void Dispose()
        {
            _element.RemoveHandler(TextCompositionManager.PreviewTextInputStartEvent, _handler);
            _element.RemoveHandler(TextCompositionManager.TextInputStartEvent, _handler);
            _element.RemoveHandler(TextCompositionManager.PreviewTextInputUpdateEvent, _handler);
            _element.RemoveHandler(TextCompositionManager.TextInputUpdateEvent, _handler);
            _element.RemoveHandler(TextCompositionManager.PreviewTextInputEvent, _handler);
            _element.RemoveHandler(TextCompositionManager.TextInputEvent, _handler);
        }

        /// <summary>Adds the handlers for the six composition events.</summary>
        private void AddHandlers()
        {
            _element.AddHandler(TextCompositionManager.PreviewTextInputStartEvent, _handler);
            _element.AddHandler(TextCompositionManager.TextInputStartEvent, _handler);
            _element.AddHandler(TextCompositionManager.PreviewTextInputUpdateEvent, _handler);
            _element.AddHandler(TextCompositionManager.TextInputUpdateEvent, _handler);
            _element.AddHandler(TextCompositionManager.PreviewTextInputEvent, _handler);
            _element.AddHandler(TextCompositionManager.TextInputEvent, _handler);
        }
    }
}
