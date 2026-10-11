// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the standard command sets: their names, owners, text and default gestures.</summary>
public sealed class CommandsTests
{
    /// <summary>The number of application commands.</summary>
    private const int ApplicationCommandCount = 23;

    /// <summary>The number of navigation commands.</summary>
    private const int NavigationCommandCount = 16;

    /// <summary>The number of media commands.</summary>
    private const int MediaCommandCount = 24;

    /// <summary>The number of component commands.</summary>
    private const int ComponentCommandCount = 27;

    /// <summary>Copy has its text, name, owner and the Control+C gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyHasTextNameOwnerAndControlCGesture()
    {
        var command = ApplicationCommands.Copy;
        await Assert.That(command.Text).IsEqualTo("Copy");
        await Assert.That(command.Name).IsEqualTo("Copy");
        await Assert.That(command.OwnerType).IsEqualTo(typeof(ApplicationCommands));
        await Assert.That(command.InputGestures.Count).IsEqualTo(1);

        var gesture = (KeyGesture)command.InputGestures[0];
        await Assert.That(gesture.Key).IsEqualTo(Key.C);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Control);
    }

    /// <summary>A command without a default gesture has an empty gesture collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CommandWithoutDefaultGestureHasNoGestures()
    {
        await Assert.That(ApplicationCommands.SaveAs.InputGestures.Count).IsEqualTo(0);
    }

    /// <summary>The media stop command uses the media stop key.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MediaStopUsesTheMediaStopKey()
    {
        var gesture = (KeyGesture)MediaCommands.Stop.InputGestures[0];
        await Assert.That(gesture.Key).IsEqualTo(Key.MediaStop);
    }

    /// <summary>Every application command is named after its property and owned by the class.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ApplicationCommandsAreNamedAfterTheirProperties() =>
        AssertCommandsAreNamedAfterTheirProperties(typeof(ApplicationCommands), ApplicationCommandCount);

    /// <summary>Every navigation command is named after its property and owned by the class.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task NavigationCommandsAreNamedAfterTheirProperties() =>
        AssertCommandsAreNamedAfterTheirProperties(typeof(NavigationCommands), NavigationCommandCount);

    /// <summary>Every media command is named after its property and owned by the class.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task MediaCommandsAreNamedAfterTheirProperties() =>
        AssertCommandsAreNamedAfterTheirProperties(typeof(MediaCommands), MediaCommandCount);

    /// <summary>Every component command is named after its property and owned by the class.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public Task ComponentCommandsAreNamedAfterTheirProperties() =>
        AssertCommandsAreNamedAfterTheirProperties(typeof(ComponentCommands), ComponentCommandCount);

    /// <summary>Checks that a command class exposes the expected number of commands, each named after its property and owned by the class.</summary>
    /// <param name="owner">The command class.</param>
    /// <param name="expectedCount">The number of command properties the class exposes.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertCommandsAreNamedAfterTheirProperties(Type owner, int expectedCount)
    {
        var count = 0;
        foreach (var property in owner.GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            if (property.PropertyType != typeof(RoutedUICommand))
            {
                continue;
            }

            count++;
            var command = property.GetValue(null) as RoutedUICommand
                ?? throw new InvalidOperationException($"The command '{property.Name}' is not set.");
            await Assert.That(command.Name).IsEqualTo(property.Name);
            await Assert.That(command.OwnerType).IsEqualTo(owner);
        }

        await Assert.That(count).IsEqualTo(expectedCount);
    }
}
