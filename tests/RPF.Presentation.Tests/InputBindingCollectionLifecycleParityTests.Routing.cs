// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks preservation of RPF's callback-safe routing snapshots and owner collection identity.</summary>
public sealed partial class InputBindingCollectionLifecycleParityTests
{
    /// <summary>
    /// Clearing the collection from a gesture's Matches callback while FindMatch iterates throws ArgumentOutOfRangeException,
    /// as in WPF: FindMatch reads this[i] on every step and the WPF indexer throws once Clear nulled the inner list. The
    /// earlier binding is therefore never reached for that event, later routing sees an empty collection and re-adding works.
    /// </summary>
    /// <param name="content">Whether to use a content-element owner.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GestureCallbacksClearingBindingsThrowArgumentOutOfRangeLikeWpf(bool content)
    {
        object owner = content ? new ContentElement() : new UIElement();
        var collection = owner is UIElement visual ? visual.InputBindings : ((ContentElement)owner).InputBindings;
        var commands = owner is UIElement commandVisual ? commandVisual.CommandBindings : ((ContentElement)owner).CommandBindings;
        var command = new RoutedCommand();
        var executions = 0;
        _ = commands.Add(new(command, (_, _) => executions++));
        _ = collection.Add(new KeyBinding(command, Key.F8, ModifierKeys.None));
        _ = collection.Add(new(command, new ClearingGesture(collection)));
        var first = new KeyEventArgs(Key.F8) { RoutedEvent = UIElement.KeyDownEvent };
        await Assert.That(() => RaiseKey(owner, first)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(first.Handled).IsFalse();
        await Assert.That(executions).IsEqualTo(0);
        await Assert.That(collection.Count).IsEqualTo(0);
        await Assert.That(owner is UIElement serializedVisual ? serializedVisual.ShouldSerializeInputBindings() : ((ContentElement)owner).ShouldSerializeInputBindings()).IsFalse();
        await Assert.That(owner is UIElement identityVisual ? identityVisual.InputBindings : ((ContentElement)owner).InputBindings).IsSameReferenceAs(collection);

        var second = new KeyEventArgs(Key.F8) { RoutedEvent = UIElement.KeyDownEvent };
        RaiseKey(owner, second);
        await Assert.That(second.Handled).IsFalse();
        await Assert.That(executions).IsEqualTo(0);
        _ = collection.Add(new KeyBinding(command, Key.F8, ModifierKeys.None));
        var third = new KeyEventArgs(Key.F8) { RoutedEvent = UIElement.KeyDownEvent };
        RaiseKey(owner, third);
        await Assert.That(third.Handled).IsTrue();
        await Assert.That(executions).IsEqualTo(1);
    }

    /// <summary>Raises a key event on either input element hierarchy.</summary>
    /// <param name="owner">The input element.</param>
    /// <param name="input">The key event.</param>
    private static void RaiseKey(object owner, KeyEventArgs input)
    {
        if (owner is UIElement visual)
        {
            visual.RaiseEvent(input);
        }
        else
        {
            ((ContentElement)owner).RaiseEvent(input);
        }
    }

    /// <summary>Clears registrations from inside the match callback.</summary>
    /// <param name="bindings">The collection to clear.</param>
    private sealed class ClearingGesture(InputBindingCollection bindings) : InputGesture
    {
        /// <inheritdoc/>
        public override bool Matches(object targetElement, InputEventArgs inputEventArgs)
        {
            bindings.Clear();
            return false;
        }
    }
}
