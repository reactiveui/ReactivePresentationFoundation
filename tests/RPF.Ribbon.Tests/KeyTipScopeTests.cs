// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>
/// Tests the scopes of key tips, the key tips the service generates, the elements that show their key tips together, and the focus
/// requests of the service. The internal members of the service are reached by reflection.
/// </summary>
[NotInParallel]
public sealed class KeyTipScopeTests
{
    /// <summary>The stage of the service outside key tip mode.</summary>
    private const string None = "None";

    /// <summary>The stage of the service while key tips are showing.</summary>
    private const string Enabled = "Enabled";

    /// <summary>The key tip of the element outside the scope.</summary>
    private const string Outside = "a";

    /// <summary>The key tip of the scope.</summary>
    private const string Scope = "g";

    /// <summary>The key tips of the window as they show.</summary>
    private const string WindowShown = "A,G";

    /// <summary>The key tips of the scope as they show.</summary>
    private const string ScopeShown = "X,Y";

    /// <summary>The key tips of the window and of a group that is no scope as they show.</summary>
    private const string UnscopedShown = "A,X,Y";

    /// <summary>The number of elements that get the first three generated key tips.</summary>
    private const int FewElements = 3;

    /// <summary>The number of elements that get more key tips than there are digits.</summary>
    private const int ManyElements = 12;

    /// <summary>The name of the internal method that names the elements an element generates key tips for.</summary>
    private const string SetAutoGenerationElements = "SetKeyTipAutoGenerationElements";

    /// <summary>The name of the internal method that names the elements whose key tips show together with that of an element.</summary>
    private const string SetCustomSiblings = "SetCustomSiblingKeyTipElements";

    /// <summary>The name of the internal method that adds a handler of the request to take the focus.</summary>
    private const string AddEnterHandler = "AddKeyTipEnterFocusHandler";

    /// <summary>The name of the internal method that removes a handler of the request to take the focus.</summary>
    private const string RemoveEnterHandler = "RemoveKeyTipEnterFocusHandler";

    /// <summary>The name of the internal method that adds a handler of the request to give the focus back.</summary>
    private const string AddExitHandler = "AddKeyTipExitRestoreFocusHandler";

    /// <summary>The name of the internal method that removes a handler of the request to give the focus back.</summary>
    private const string RemoveExitHandler = "RemoveKeyTipExitRestoreFocusHandler";

    /// <summary>
    /// Verifies the key tip of a scope shows the key tips of the scope, and that Escape goes back to the key tips of the window and
    /// then leaves key tip mode.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheKeyTipOfAScopeShowsItsKeyTipsAndEscapeGoesBack()
    {
        var (atWindow, accessed, steps, escapeHandled) = await KeyTipScene.Run(static () =>
        {
            var scope = CreateScope();
            KeyTipService.SetKeyTip(scope, Scope);
            using var scene = new KeyTipScene(KeyTipScene.CreateTarget(Outside), scope);
            var count = 0;
            KeyTipService.AddKeyTipAccessedHandler(scope, (_, _) => count++);
            scene.TapAlt();
            var window = scene.ShownKeyTips;
            _ = scene.Type(Scope);
            List<(string, string)> states = [(KeyTipScene.State, scene.ShownKeyTips)];
            KeyTipScene.Pump();
            states.Add((KeyTipScene.State, scene.ShownKeyTips));
            var handled = scene.Press(Key.Escape);
            KeyTipScene.Pump();
            states.Add((KeyTipScene.State, scene.ShownKeyTips));
            _ = scene.Press(Key.Escape);
            KeyTipScene.Pump();
            states.Add((KeyTipScene.State, scene.ShownKeyTips));
            return (window, count, states, handled);
        });

        (string, string)[] expected = [(Enabled, string.Empty), (Enabled, ScopeShown), (Enabled, WindowShown), (None, string.Empty)];
        await Assert.That(atWindow).IsEqualTo(WindowShown);
        await Assert.That(accessed).IsEqualTo(1);
        await Assert.That(steps.SequenceEqual(expected)).IsTrue();
        await Assert.That(escapeHandled).IsTrue();
    }

    /// <summary>
    /// Verifies Escape leaves key tip mode from any scope while Alt is held. Control is held too, because Escape with Alt alone is a
    /// system key, which key tip mode leaves to the system as WPF does.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EscapeWithAltLeavesTheModeFromAnyScope()
    {
        var (afterSystemKey, left) = await KeyTipScene.Run(static () =>
        {
            var scope = CreateScope();
            KeyTipService.SetKeyTip(scope, Scope);
            using var scene = new KeyTipScene(KeyTipScene.CreateTarget(Outside), scope);
            scene.TapAlt();
            _ = scene.Type(Scope);
            KeyTipScene.Pump();
            _ = scene.Press(Key.Escape, ModifierKeys.Alt);
            KeyTipScene.Pump();
            var system = (KeyTipScene.State, scene.ShownKeyTips);
            _ = scene.Press(Key.Escape, ModifierKeys.Alt | ModifierKeys.Control);
            KeyTipScene.Pump();
            return (system, (KeyTipScene.State, scene.ShownKeyTips));
        });

        await Assert.That(afterSystemKey).IsEqualTo((Enabled, ScopeShown));
        await Assert.That(left).IsEqualTo((None, string.Empty));
    }

    /// <summary>
    /// Verifies a handler of the access event can name the scope whose key tips show next, and that naming an element that is no
    /// scope is an error.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AHandlerNamesTheScopeToShow()
    {
        var (atWindow, atScope, refused) = await KeyTipScene.Run(static () =>
        {
            var scope = CreateScope();
            var opener = KeyTipScene.CreateTarget(Outside);
            DependencyObject target = scope;
            KeyTipService.AddKeyTipAccessedHandler(opener, (_, e) => e.TargetKeyTipScope = target);
            using var scene = new KeyTipScene(opener, scope);
            scene.TapAlt();
            var window = scene.ShownKeyTips;
            _ = scene.Type(Outside);
            KeyTipScene.Pump();
            var shown = (KeyTipScene.State, scene.ShownKeyTips);
            KeyTipService.DismissKeyTips();
            target = scope.Children[0];
            scene.TapAlt();
            try
            {
                _ = scene.Type(Outside);
                return (window, shown, false);
            }
            catch (InvalidOperationException)
            {
                return (window, shown, true);
            }
        });

        await Assert.That(atWindow).IsEqualTo("A");
        await Assert.That(atScope).IsEqualTo((Enabled, ScopeShown));
        await Assert.That(refused).IsTrue();
    }

    /// <summary>Verifies the elements below an element move to it when it becomes a scope, and back when it stops being one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ElementsFollowAChangeOfScope()
    {
        var shown = await KeyTipScene.Run(static () =>
        {
            var group = CreateScope();
            KeyTipService.SetIsKeyTipScope(group, false);
            using var scene = new KeyTipScene(KeyTipScene.CreateTarget(Outside), group);
            scene.TapAlt();
            var withoutScope = scene.ShownKeyTips;
            KeyTipService.DismissKeyTips();
            KeyTipService.SetIsKeyTipScope(group, true);
            scene.TapAlt();
            var withScope = scene.ShownKeyTips;
            KeyTipService.DismissKeyTips();
            KeyTipService.SetIsKeyTipScope(group, false);
            scene.TapAlt();
            return (withoutScope, withScope, scene.ShownKeyTips);
        });

        await Assert.That(shown).IsEqualTo((UnscopedShown, "A", UnscopedShown));
    }

    /// <summary>
    /// Verifies the elements an element generates key tips for get the digits from one, that typing one accesses its element, and
    /// that the generated key tips are taken away when key tip mode is left.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipsAreGeneratedForTheNamedElements()
    {
        var (shown, generated, accessed, after) = await KeyTipScene.Run(static () =>
        {
            var (host, items) = CreateGeneratingHost(FewElements);
            using var scene = new KeyTipScene(host);
            var index = -1;
            KeyTipService.AddKeyTipAccessedHandler(host, (_, e) => index = Array.FindIndex(items, item => ReferenceEquals(item, e.OriginalSource)));
            scene.TapAlt();
            var keyTips = scene.ShownKeyTips;
            var joined = JoinKeyTips(items);
            _ = scene.Type("2");
            return (keyTips, joined, index, (KeyTipScene.State, JoinKeyTips(items)));
        });

        await Assert.That(shown).IsEqualTo("1,2,3");
        await Assert.That(generated).IsEqualTo("1,2,3");
        await Assert.That(accessed).IsEqualTo(1);
        await Assert.That(after).IsEqualTo((None, ",,"));
    }

    /// <summary>Verifies the key tips that are generated after the nine digits start with a zero and count down from nine.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GeneratedKeyTipsGoOnAfterTheDigits()
    {
        var generated = await KeyTipScene.Run(static () =>
        {
            var (host, items) = CreateGeneratingHost(ManyElements);
            using var scene = new KeyTipScene(host);
            scene.TapAlt();
            return JoinKeyTips(items);
        });

        await Assert.That(generated).IsEqualTo("1,2,3,4,5,6,7,8,9,09,08,07");
    }

    /// <summary>Verifies the key tips of the elements an element names as its siblings show together with its own, whatever their scope.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SiblingsShowTheirKeyTipsTogether()
    {
        var shown = await KeyTipScene.Run(static () =>
        {
            var scope = CreateScope();
            var outside = KeyTipScene.CreateTarget(Outside);
            DependencyObject[] siblings = [scope.Children[1]];
            KeyTipScene.SetInternal(SetCustomSiblings, outside, siblings);
            using var scene = new KeyTipScene(outside, scope);
            scene.TapAlt();
            return scene.ShownKeyTips;
        });

        await Assert.That(shown).IsEqualTo("A,Y");
    }

    /// <summary>
    /// Verifies the service asks for the focus when the key that entered key tip mode is released with the key tips showing, asks to
    /// give it back when the mode is left with Escape, stops asking at the first handler that takes it, and no longer asks a handler
    /// that was removed.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheServiceAsksForTheFocusAndToGiveItBack()
    {
        var (asked, senderIsTheSource) = await KeyTipScene.Run(static () =>
        {
            using var scene = new KeyTipScene(KeyTipScene.CreateTarget(Outside));
            List<string> log = [];
            object? sender = null;
            Func<object, EventArgs, bool> enter = (source, _) =>
            {
                log.Add(nameof(enter));
                sender = source;
                return true;
            };
            Func<object, EventArgs, bool> afterEnter = (_, _) =>
            {
                log.Add(nameof(afterEnter));
                return false;
            };
            Func<object, EventArgs, bool> exit = (_, _) =>
            {
                log.Add(nameof(exit));
                return false;
            };
            Delegate[] kept =
            [
                KeyTipScene.ChangeFocusHandler(AddEnterHandler, enter),
                KeyTipScene.ChangeFocusHandler(AddEnterHandler, afterEnter),
                KeyTipScene.ChangeFocusHandler(AddExitHandler, exit),
            ];
            scene.TapAlt();
            log.Add("|");
            _ = scene.Press(Key.Escape);
            log.Add("|");
            scene.TapAlt();
            KeyTipService.DismissKeyTips();
            log.Add("|");
            _ = KeyTipScene.ChangeFocusHandler(RemoveEnterHandler, enter);
            _ = KeyTipScene.ChangeFocusHandler(RemoveEnterHandler, afterEnter);
            _ = KeyTipScene.ChangeFocusHandler(RemoveExitHandler, exit);
            scene.TapAlt();
            _ = scene.Press(Key.Escape);
            GC.KeepAlive(kept);
            return (string.Join(' ', log), ReferenceEquals(sender, PresentationSource.FromVisual(scene.Window)));
        });

        await Assert.That(asked).IsEqualTo("enter | exit | enter |");
        await Assert.That(senderIsTheSource).IsTrue();
    }

    /// <summary>Creates a panel that names its buttons, which have no key tips, as the elements it generates key tips for.</summary>
    /// <param name="count">The number of buttons.</param>
    /// <returns>The panel and its buttons.</returns>
    private static (StackPanel Host, Button[] Items) CreateGeneratingHost(int count)
    {
        var host = new StackPanel();
        var items = new Button[count];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = KeyTipScene.CreateTarget(null);
            _ = host.Children.Add(items[index]);
        }

        KeyTipScene.SetInternal(SetAutoGenerationElements, host, items);
        return (host, items);
    }

    /// <summary>Joins the key tips of elements with commas.</summary>
    /// <param name="items">The elements.</param>
    /// <returns>The key tips.</returns>
    private static string JoinKeyTips(Button[] items)
    {
        var keyTips = new string[items.Length];
        for (var index = 0; index < items.Length; index++)
        {
            keyTips[index] = KeyTipService.GetKeyTip(items[index]);
        }

        return string.Join(',', keyTips);
    }

    /// <summary>Creates a panel that is a scope of key tips, with two elements whose key tips are X and Y.</summary>
    /// <returns>The panel.</returns>
    private static StackPanel CreateScope()
    {
        var scope = new StackPanel();
        KeyTipService.SetIsKeyTipScope(scope, true);
        _ = scope.Children.Add(KeyTipScene.CreateTarget("x"));
        _ = scope.Children.Add(KeyTipScene.CreateTarget("y"));
        return scope;
    }
}
