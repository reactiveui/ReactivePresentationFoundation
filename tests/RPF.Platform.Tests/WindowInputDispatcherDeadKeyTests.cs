// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies how the dispatcher routes the accent of a dead key and the keys of the numeric keypad that the hosts report.</summary>
[NotInParallel]
public sealed class WindowInputDispatcherDeadKeyTests
{
    /// <summary>The ABI committed-text event kind.</summary>
    private const uint CommittedText = 3;

    /// <summary>The ABI dead key accent event kind.</summary>
    private const uint DeadText = 4;

    /// <summary>The ABI code of the numeric keypad 0 key.</summary>
    private const uint NumPadZeroCode = 57;

    /// <summary>The ABI code of the numeric keypad 9 key.</summary>
    private const uint NumPadNineCode = 66;

    /// <summary>The ABI code of the numeric keypad decimal key, the last code of the table.</summary>
    private const uint NumPadDecimalCode = 68;

    /// <summary>The first ABI code that no key uses.</summary>
    private const uint FirstUnusedCode = 69;

    /// <summary>The ABI Control modifier.</summary>
    private const uint ControlModifier = 2;

    /// <summary>The spacing acute accent.</summary>
    private const uint AcuteScalar = 0xB4;

    /// <summary>The letter e.</summary>
    private const uint LetterE = 0x65;

    /// <summary>The letter e with an acute accent.</summary>
    private const uint EAcuteScalar = 0xE9;

    /// <summary>A dead key and the character after it make one composition whose text input carries the composed character.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeadKeyAccentAndCharacterRaiseOneTextInput()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var texts = new List<string>();
        var starts = 0;
        target.TextInput += (_, e) => texts.Add(e.Text);
        target.AddHandler(TextCompositionManager.TextInputStartEvent, new TextCompositionEventHandler((_, _) => starts++));
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);

        input.Dispatch(new() { Version = 1, Kind = DeadText, Scalar = AcuteScalar });
        var pending = TextInputReports.HasDeadKeyComposition;
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = EAcuteScalar });
        input.Deactivate();

        await Assert.That(pending).IsTrue();
        await Assert.That(TextInputReports.HasDeadKeyComposition).IsFalse();
        await Assert.That(starts).IsEqualTo(1);
        await Assert.That(string.Join(",", texts)).IsEqualTo("é");
    }

    /// <summary>A dead key that is typed with Control is a shortcut and starts no composition.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeadKeyTypedWithControlStartsNoComposition()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);

        input.Dispatch(new() { Version = 1, Kind = DeadText, Scalar = AcuteScalar, Modifiers = ControlModifier });
        var pending = TextInputReports.HasDeadKeyComposition;
        input.Deactivate();

        await Assert.That(pending).IsFalse();
    }

    /// <summary>Losing the activation ends a pending dead key composition, so the accent does not combine with later text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeactivationEndsAPendingDeadKey()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var texts = new List<string>();
        target.TextInput += (_, e) => texts.Add(e.Text);
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);

        input.Dispatch(new() { Version = 1, Kind = DeadText, Scalar = AcuteScalar });
        input.Deactivate();

        await Assert.That(TextInputReports.HasDeadKeyComposition).IsFalse();
        await Assert.That(texts.Count).IsEqualTo(1);
        await Assert.That(texts[0]).IsEqualTo(string.Empty);
    }

    /// <summary>The key codes of the numeric keypad decode to the keys of WPF.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NumericKeypadCodesDecodeToTheNumPadKeys()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var keys = new List<Key>();
        root.KeyDown += (_, e) => keys.Add(e.Key);
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);

        input.Dispatch(new() { Version = 1, Kind = 1, Key = NumPadZeroCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = NumPadNineCode });
        input.Dispatch(new() { Version = 1, Kind = 1, Key = NumPadDecimalCode });
        input.Deactivate();

        await Assert.That(keys[0]).IsEqualTo(Key.NumPad0);
        await Assert.That(keys[1]).IsEqualTo(Key.NumPad9);
        await Assert.That(keys[2]).IsEqualTo(Key.Decimal);
        await Assert.That(() => input.Dispatch(new() { Version = 1, Kind = 1, Key = FirstUnusedCode })).Throws<InvalidOperationException>();
    }

    /// <summary>A character that is not preceded by a dead key is raised directly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CharacterWithoutADeadKeyIsRaisedDirectly()
    {
        var root = new Grid();
        var target = new UIElement { Focusable = true };
        _ = root.Children.Add(target);
        var texts = new List<string>();
        target.TextInput += (_, e) => texts.Add(e.Text);
        _ = target.Focus();
        var input = new WindowInputDispatcher(root);

        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = LetterE });
        input.Deactivate();

        await Assert.That(string.Join(",", texts)).IsEqualTo("e");
    }
}
