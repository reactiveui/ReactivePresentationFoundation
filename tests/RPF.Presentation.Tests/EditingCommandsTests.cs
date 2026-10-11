// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the editing command set: its member count, the naming and ownership of each command, and the default gestures of the formatting commands.</summary>
public sealed class EditingCommandsTests
{
    /// <summary>The number of editing commands.</summary>
    private const int EditingCommandCount = 54;

    /// <summary>The number of editing commands is the WPF count, and each is named after its property and owned by the class.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditingCommandsAreNamedAfterTheirProperties()
    {
        var count = 0;
        foreach (var property in typeof(EditingCommands).GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            count++;
            var command = property.GetValue(null) as RoutedUICommand
                ?? throw new InvalidOperationException($"The command '{property.Name}' is not set.");
            await Assert.That(command.Name).IsEqualTo(property.Name);
            await Assert.That(command.OwnerType).IsEqualTo(typeof(EditingCommands));
        }

        await Assert.That(count).IsEqualTo(EditingCommandCount);
    }

    /// <summary>Toggle bold uses Control+B and is textually named Toggle Bold.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToggleBoldUsesControlB()
    {
        var command = EditingCommands.ToggleBold;
        await Assert.That(command.Text).IsEqualTo("Toggle Bold");
        var gesture = (KeyGesture)command.InputGestures[0];
        await Assert.That(gesture.Key).IsEqualTo(Key.B);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Control);
    }
}
