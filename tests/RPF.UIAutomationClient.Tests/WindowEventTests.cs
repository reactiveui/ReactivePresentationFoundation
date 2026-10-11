// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the window opened and closed events and the client-side provider registration.</summary>
[NotInParallel]
public sealed class WindowEventTests
{
    /// <summary>The handle that the registered factory answers for.</summary>
    private const int KnownHandle = 0x7777;

    /// <summary>Verifies a handler below the root hears windows open and close.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReceivesWindowOpenedAndClosed()
    {
        var result = await UiaScene.Run(static () =>
        {
            List<string> seen = [];
            AutomationEventHandler opened = (sender, e) => seen.Add($"opened:{((AutomationElement)sender).Current.Name}:{e.EventId.Id == WindowPattern.WindowOpenedEvent.Id}");
            AutomationEventHandler closed = (sender, e) => seen.Add($"closed:{e.GetType().Name}:{((WindowClosedEventArgs)e).GetRuntimeId().Length > 0}");
            var root = AutomationElement.RootElement;
            Automation.AddAutomationEventHandler(WindowPattern.WindowOpenedEvent, root, TreeScope.Descendants, opened);
            Automation.AddAutomationEventHandler(WindowPattern.WindowClosedEvent, root, TreeScope.Descendants, closed);
            using (UiaScene scene = new())
            {
                scene.Window.Title = "Scene";
            }

            Automation.RemoveAutomationEventHandler(WindowPattern.WindowOpenedEvent, root, opened);
            Automation.RemoveAutomationEventHandler(WindowPattern.WindowClosedEvent, root, closed);
            using UiaScene later = new();
            return string.Join(',', seen);
        });

        await Assert.That(result).IsEqualTo("opened:Scene:True,closed:WindowClosedEventArgs:True");
    }

    /// <summary>Verifies the scope rules of the window closed event.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValidatesTheScopeOfWindowClosed()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var button = UiaFind.ById(window, UiaFind.ButtonId);
            return UiaFind.Join(
                Add(AutomationElement.RootElement, TreeScope.Children),
                Add(AutomationElement.RootElement, TreeScope.Descendants),
                Add(window, TreeScope.Element),
                Add(window, TreeScope.Children),
                Add(button, TreeScope.Element),
                Add(button, TreeScope.Ancestors | TreeScope.Element | TreeScope.Descendants));
        });

        await Assert.That(result).IsEqualTo("False|True|True|False|False|True");
    }

    /// <summary>Verifies a client-side provider factory supplies the element of an unknown handle.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UsesClientSideProvidersForUnknownHandles()
    {
        ClientSettings.RegisterClientSideProviders(
        [
            new(static (hwnd, child, obj) => hwnd == (IntPtr)KnownHandle ? new FakePatternElement() : null!, null),
            new(static (_, _, _) => new FakePatternElement(), "never"),
        ]);
        ClientSettings.RegisterClientSideProviderAssembly(new("Some.Assembly"));
        var known = AutomationElement.FromHandle((IntPtr)KnownHandle);

        await Assert.That(known.Current.Name).IsEqualTo("Fake");
        await Assert.That(static () => AutomationElement.FromHandle((IntPtr)1)).Throws<ElementNotAvailableException>();
        await Assert.That(static () => ClientSettings.RegisterClientSideProviders(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => ClientSettings.RegisterClientSideProviderAssembly(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Tries to register a window closed handler and tells whether it was accepted.</summary>
    /// <param name="element">The element.</param>
    /// <param name="scope">The scope.</param>
    /// <returns>True when the handler was accepted.</returns>
    private static bool Add(AutomationElement element, TreeScope scope)
    {
        AutomationEventHandler handler = static (_, _) => { };
        try
        {
            Automation.AddAutomationEventHandler(WindowPattern.WindowClosedEvent, element, scope, handler);
            Automation.RemoveAutomationEventHandler(WindowPattern.WindowClosedEvent, element, handler);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
