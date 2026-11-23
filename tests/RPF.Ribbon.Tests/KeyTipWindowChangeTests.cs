// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace RPF.Ribbon.Tests;

/// <summary>Tests that key tip mode ends when its window is deactivated, moves or changes its size, and where the key tip of a scroll viewer that cannot clip is drawn.</summary>
[NotInParallel]
public sealed class KeyTipWindowChangeTests
{
    /// <summary>The stage of the service outside key tip mode.</summary>
    private const string None = "None";

    /// <summary>The stage of the service while key tips are showing.</summary>
    private const string Enabled = "Enabled";

    /// <summary>The key tip of the element.</summary>
    private const string Tip = "a";

    /// <summary>The key tip as it shows: in capitals.</summary>
    private const string TipShown = "A";

    /// <summary>The distance the window grows by.</summary>
    private const double Distance = 20;

    /// <summary>The height of the scroll viewer.</summary>
    private const double ViewerHeight = 40;

    /// <summary>The name of the method of a window that raises the event of its deactivation.</summary>
    private const string OnDeactivated = "OnDeactivated";

    /// <summary>The name of the method of a window that raises the event of its move.</summary>
    private const string OnLocationChanged = "OnLocationChanged";

    /// <summary>Verifies key tip mode ends when the window is deactivated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DeactivatingTheWindowLeavesTheMode()
    {
        var (before, after) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            scene.TapAlt();
            var state = KeyTipScene.State;
            RaiseWindowEvent(scene.Window, OnDeactivated);
            return (state, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(before).IsEqualTo(Enabled);
        await Assert.That(after).IsEqualTo((None, string.Empty));
    }

    /// <summary>Verifies key tip mode ends when the window changes its size or its place.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ResizingOrMovingTheWindowLeavesTheMode()
    {
        var (afterResize, afterMove) = await KeyTipScene.Run(static () =>
        {
            using var scene = CreateScene();
            scene.TapAlt();
            scene.Window.Width += Distance;
            scene.Window.UpdateLayout();
            KeyTipScene.Pump();
            var resized = KeyTipScene.State;
            scene.TapAlt();
            var entered = KeyTipScene.State;
            RaiseWindowEvent(scene.Window, OnLocationChanged);
            return (resized, (entered, KeyTipScene.State));
        });

        await Assert.That(afterResize).IsEqualTo(None);
        await Assert.That(afterMove).IsEqualTo((Enabled, None));
    }

    /// <summary>Verifies the key tip of an element in a scroll viewer that cannot clip key tips is drawn in the adorner layer of the window.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipsOfAScrollViewerThatCannotClipAreDrawnInTheWindowLayer()
    {
        var shown = await KeyTipScene.Run(static () =>
        {
            var viewer = new ScrollViewer { Content = KeyTipScene.CreateTarget(Tip), Height = ViewerHeight };
            KeyTipScene.SetInternal("SetCanClipKeyTip", viewer, false);
            using var scene = new KeyTipScene(viewer);
            scene.Window.UpdateLayout();
            scene.TapAlt();
            return scene.ShownKeyTips;
        });

        await Assert.That(shown).IsEqualTo(TipShown);
    }

    /// <summary>Raises an event of a window through the protected method that raises it.</summary>
    /// <param name="window">The window.</param>
    /// <param name="methodName">The name of the method.</param>
    private static void RaiseWindowEvent(Window window, string methodName) =>
        _ = typeof(Window).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(window, [EventArgs.Empty]);

    /// <summary>Creates a scene with one element that has a key tip.</summary>
    /// <returns>The scene.</returns>
    private static KeyTipScene CreateScene() => new(KeyTipScene.CreateTarget(Tip));
}
