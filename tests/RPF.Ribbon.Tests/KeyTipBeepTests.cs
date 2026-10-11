// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests that key tip mode tells the user, through the beep hook of the ribbon, about a key tip that cannot be accessed.</summary>
[NotInParallel]
public sealed class KeyTipBeepTests
{
    /// <summary>The key tip of the first element.</summary>
    private const string First = "a";

    /// <summary>The key tip of the second element.</summary>
    private const string Second = "b";

    /// <summary>The number of keys that beeped at the end.</summary>
    private const int Twice = 2;

    /// <summary>The name of the property that holds the beep action.</summary>
    private const string BeepActionName = "BeepAction";

    /// <summary>The name of the type that holds the beep action.</summary>
    private const string HelperTypeName = "System.Windows.Controls.Ribbon.RibbonHelper";

    /// <summary>Verifies the key tip of a disabled element and text that no key tip starts with beep, and a key tip that can be accessed does not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OnlyKeyTipsThatCannotBeAccessedBeep()
    {
        var (afterAccess, afterDisabled, afterStranger) = await KeyTipScene.Run(static () =>
        {
            var beeps = 0;
            var property = typeof(RibbonControlLength).Assembly.GetType(HelperTypeName)!.GetProperty(BeepActionName, BindingFlags.NonPublic | BindingFlags.Static)!;
            var original = property.GetValue(null);
            property.SetValue(null, new Action(() => beeps++));
            try
            {
                var disabled = KeyTipScene.CreateTarget(Second);
                disabled.IsEnabled = false;
                using var scene = new KeyTipScene(KeyTipScene.CreateTarget(First), disabled);
                scene.TapAlt();
                _ = scene.Type(First);
                var accessed = beeps;
                scene.TapAlt();
                _ = scene.Type(Second);
                var onDisabled = beeps;
                _ = scene.Type("x");
                return (accessed, onDisabled, beeps);
            }
            finally
            {
                property.SetValue(null, original);
            }
        });

        await Assert.That(afterAccess).IsEqualTo(0);
        await Assert.That(afterDisabled).IsEqualTo(1);
        await Assert.That(afterStranger).IsEqualTo(Twice);
    }
}
