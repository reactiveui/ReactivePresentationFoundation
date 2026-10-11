// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the automation event handlers over the events that the peers of real controls raise.</summary>
[NotInParallel]
public sealed class EventTests
{
    /// <summary>Counts the calls of the handler that does nothing else.</summary>
    private static int _noOpCalls;

    /// <summary>Verifies the invoked event reaches a handler for the button, and not after the handler is removed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReceivesTheInvokedEvent()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var button = UiaFind.ById(scene, UiaFind.ButtonId);
            List<string> sources = [];
            AutomationEventHandler handler = (sender, e) => sources.Add($"{((AutomationElement)sender).Current.AutomationId}:{e.EventId.ProgrammaticName}");
            var before = AutomationInteropProvider.ClientsAreListening;
            Automation.AddAutomationEventHandler(InvokePattern.InvokedEvent, button, TreeScope.Element, handler);
            var during = AutomationInteropProvider.ClientsAreListening;
            var invoke = (InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern);
            invoke.Invoke();
            UiaScene.Pump();
            Automation.RemoveAutomationEventHandler(InvokePattern.InvokedEvent, button, handler);
            invoke.Invoke();
            UiaScene.Pump();
            return UiaFind.Join(before, during, AutomationInteropProvider.ClientsAreListening, string.Join(',', sources));
        });

        await Assert.That(result).IsEqualTo("False|True|False|okButton:InvokePatternIdentifiers.InvokedEvent");
    }

    /// <summary>Ordinary raises use the explicit event ID, while specialized data selects its own event path.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RoutesExplicitAndSpecializedEventIdentifiers()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var provider = AutomationInteropProvider.HostProviderFromHandle(scene.Handle)!;
            List<string> received = [];
            AutomationEventHandler handler = (_, e) => received.Add($"{e.EventId.ProgrammaticName}:{e.GetType().Name}");
            StructureChangedEventHandler structureHandler = (_, _) => received.Add("structure");
            Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, window, TreeScope.Element, handler);
            Automation.AddAutomationEventHandler(AutomationElement.MenuClosedEvent, window, TreeScope.Element, handler);
            Automation.AddAutomationEventHandler(AutomationElement.NotificationEvent, window, TreeScope.Element, handler);
            Automation.AddStructureChangedEventHandler(window, TreeScope.Element, structureHandler);
            try
            {
                AutomationInteropProvider.RaiseAutomationEvent(AutomationElement.MenuOpenedEvent, provider, new(AutomationElement.MenuClosedEvent));
                AutomationInteropProvider.RaiseAutomationEvent(AutomationElement.MenuOpenedEvent, provider, new StructureChangedEventArgs(StructureChangeType.ChildAdded, [1]));
                var notification = new NotificationEventArgs(AutomationNotificationKind.ActionCompleted, AutomationNotificationProcessing.All, "done", "activity");
                AutomationInteropProvider.RaiseAutomationEvent(AutomationElement.MenuOpenedEvent, provider, notification);
                return string.Join('|', received);
            }
            finally
            {
                Automation.RemoveAllEventHandlers();
            }
        });

        var expected = string.Join(
            '|',
            "AutomationElementIdentifiers.MenuOpenedEvent:AutomationEventArgs",
            "AutomationElementIdentifiers.MenuOpenedEvent:AutomationEventArgs",
            "AutomationElementIdentifiers.NotificationEvent:NotificationEventArgs");
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>Verifies the scope decides which elements a handler hears.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HonoursTheScopeOfAHandler()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var panel = TreeWalker.ControlViewWalker.GetParent(UiaFind.ById(window, UiaFind.ButtonId));
            var peer = UIElementAutomationPeer.CreatePeerForElement(scene.TextBox)!;
            var onElement = 0;
            var onChildren = 0;
            var onDescendants = 0;
            var onAncestors = 0;
            AutomationEventHandler elementHandler = (_, _) => onElement++;
            AutomationEventHandler childrenHandler = (_, _) => onChildren++;
            AutomationEventHandler descendantsHandler = (_, _) => onDescendants++;
            AutomationEventHandler ancestorsHandler = (_, _) => onAncestors++;
            Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, UiaFind.ById(window, UiaFind.EditId), TreeScope.Element, elementHandler);
            Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, panel, TreeScope.Children, childrenHandler);
            Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, window, TreeScope.Descendants, descendantsHandler);
            Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, UiaFind.ById(window, UiaFind.EditId), TreeScope.Ancestors, ancestorsHandler);
            peer.RaiseAutomationEvent(AutomationEvents.MenuOpened);
            peer.RaiseAutomationEvent(AutomationEvents.MenuClosed);
            Automation.RemoveAllEventHandlers();
            peer.RaiseAutomationEvent(AutomationEvents.MenuOpened);
            return UiaFind.Join(onElement, onChildren, onDescendants, onAncestors, AutomationInteropProvider.ClientsAreListening);
        });

        await Assert.That(result).IsEqualTo("1|1|1|0|False");
    }

    /// <summary>Verifies the property changed event carries the property and both values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReceivesPropertyChanges()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var box = UiaFind.ById(scene, UiaFind.CheckBoxId);
            List<string> changes = [];
            AutomationPropertyChangedEventHandler handler = (sender, e) => changes.Add($"{Automation.PropertyName(e.Property)}:{e.OldValue}>{e.NewValue}");
            Automation.AddAutomationPropertyChangedEventHandler(box, TreeScope.Element, handler, TogglePattern.ToggleStateProperty);
            ((TogglePattern)box.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
            UiaScene.Pump();
            UIElementAutomationPeer.CreatePeerForElement(scene.CheckBox)!.RaisePropertyChangedEvent(AutomationElement.NameProperty, "a", "b");
            Automation.RemoveAutomationPropertyChangedEventHandler(box, handler);
            ((TogglePattern)box.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
            UiaScene.Pump();
            return string.Join(',', changes);
        });

        await Assert.That(result).IsEqualTo("ToggleState:Off>On");
    }

    /// <summary>Verifies the focus changed event reports the element that got the focus.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReceivesFocusChanges()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            List<string> focused = [];
            AutomationFocusChangedEventHandler handler = (sender, e) => focused.Add($"{((AutomationElement)sender).Current.AutomationId}:{e.ObjectId}");
            Automation.AddAutomationFocusChangedEventHandler(handler);
            _ = scene.TextBox.Focus();
            UiaScene.Pump();
            _ = scene.Button.Focus();
            UiaScene.Pump();
            Automation.RemoveAutomationFocusChangedEventHandler(handler);
            _ = scene.TextBox.Focus();
            UiaScene.Pump();
            return string.Join(',', focused);
        });

        await Assert.That(result).IsEqualTo("edit:-4,okButton:-4");
    }

    /// <summary>Verifies the structure changed event is raised when children are added below the element a handler listens to.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReceivesStructureChanges()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var count = 0;
            StructureChangedEventHandler handler = (_, _) => count++;
            Automation.AddStructureChangedEventHandler(window, TreeScope.Subtree, handler);
            var panel = (StackPanel)scene.Window.Content;
            _ = panel.Children.Add(new Button());
            scene.Window.UpdateLayout();
            UiaScene.Pump();
            Automation.RemoveAllEventHandlers();
            return count > 0;
        });

        await Assert.That(result).IsTrue();
    }

    /// <summary>Verifies the arguments of the handler methods are validated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValidatesTheArgumentsOfHandlers()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            return UiaFind.Join(
                UiaFind.ThrowsArgument(static e => Automation.AddAutomationEventHandler(AutomationElement.AutomationFocusChangedEvent, e, TreeScope.Element, NoOp), window),
                UiaFind.ThrowsArgument(static e => Automation.AddAutomationEventHandler(AutomationElement.StructureChangedEvent, e, TreeScope.Element, NoOp), window),
                UiaFind.ThrowsArgument(static e => Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, e, 0, NoOp), window),
                UiaFind.ThrowsArgument(static e => Automation.AddAutomationPropertyChangedEventHandler(e, TreeScope.Element, OnProperty), window),
                UiaFind.ThrowsNull(static e => Automation.AddAutomationEventHandler(AutomationElement.MenuOpenedEvent, e, TreeScope.Element, null!), window),
                AutomationInteropProvider.ClientsAreListening);
        });

        await Assert.That(result).IsEqualTo("True|True|True|True|True|False");
    }

    /// <summary>Handles an automation event and does nothing else.</summary>
    /// <param name="sender">The source.</param>
    /// <param name="e">The event data.</param>
    private static void NoOp(object sender, AutomationEventArgs e) => _ = Interlocked.Increment(ref _noOpCalls);

    /// <summary>Handles a property change and does nothing else.</summary>
    /// <param name="sender">The source.</param>
    /// <param name="e">The event data.</param>
    private static void OnProperty(object sender, AutomationPropertyChangedEventArgs e) => _ = Interlocked.Increment(ref _noOpCalls);
}
