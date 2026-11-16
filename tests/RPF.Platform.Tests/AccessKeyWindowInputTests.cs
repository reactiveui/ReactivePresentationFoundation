// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies that native text typed with Alt reaches access keys as system text, as WPF reports it.</summary>
[NotInParallel]
public sealed class AccessKeyWindowInputTests
{
    /// <summary>The ABI committed-text event kind.</summary>
    private const uint CommittedText = 3;

    /// <summary>The ABI Alt modifier.</summary>
    private const uint AltModifier = 1;

    /// <summary>The ABI Alt and Control modifiers, which a host reports for AltGr.</summary>
    private const uint AltGrModifiers = 3;

    /// <summary>Clears focus after each test.</summary>
    [After(Test)]
    public void AfterTest() => _ = Keyboard.Focus(null);

    /// <summary>
    /// Alt with a letter is system text: the focused text box does not insert it and the button with that access key is clicked. On macOS,
    /// Option arrives as Alt and types characters, so there the letter is text.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AltLetterIsSystemTextThatInvokesTheAccessKey()
    {
        var root = new StackPanel();
        var editor = new TextBox();
        var save = new Button { Content = new AccessText { Text = "_Save" } };
        var clicks = 0;
        save.Click += (_, _) => clicks++;
        _ = root.Children.Add(editor);
        _ = root.Children.Add(save);
        _ = editor.Focus();
        var input = new WindowInputDispatcher(root);

        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = 's', Modifiers = AltModifier });
        input.Dispatch(new() { Version = 1, Kind = CommittedText, Scalar = '@', Modifiers = AltGrModifiers });
        input.Deactivate();

        var macOS = OperatingSystem.IsMacOS();
        await Assert.That(editor.Text).IsEqualTo(macOS ? "s@" : "@");
        await Assert.That(clicks).IsEqualTo(macOS ? 0 : 1);
    }
}
