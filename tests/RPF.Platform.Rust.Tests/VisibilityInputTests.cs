// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Rust.Tests;

/// <summary>Verifies native keyboard traversal excludes invisible visual subtrees.</summary>
public sealed class VisibilityInputTests
{
    /// <summary>Tab skips descendants of hidden and collapsed containers.</summary>
    /// <param name="visibility">The invisible ancestor state.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Visibility.Hidden)]
    [Arguments(Visibility.Collapsed)]
    public async Task TabSkipsInvisibleSubtrees(Visibility visibility)
    {
        const uint TabCode = 2;
        var hiddenEditor = new TextBox();
        var visibleEditor = new TextBox();
        var root = new Grid();
        _ = root.Children.Add(new Border { Child = hiddenEditor, Visibility = visibility });
        _ = root.Children.Add(visibleEditor);
        _ = Keyboard.Focus(null);
        var input = new WindowInputDispatcher(root);
        input.Dispatch(new() { Version = 1, Kind = 1, Key = TabCode });
        var focused = Keyboard.FocusedElement;
        input.Deactivate();
        await Assert.That(focused).IsSameReferenceAs(visibleEditor);
        await Assert.That(hiddenEditor.IsKeyboardFocused).IsFalse();
    }
}
