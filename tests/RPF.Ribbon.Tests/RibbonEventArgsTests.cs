// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the event data and the commands of the ribbon.</summary>
public sealed class RibbonEventArgsTests
{
    /// <summary>A key tip offset.</summary>
    private const double Offset = 4.5;

    /// <summary>Verifies the event data carry their routed events and their starting values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EventDataCarryTheirEventsAndDefaults()
    {
        var target = new UIElement();
        var dismiss = new RibbonDismissPopupEventArgs();
        var mouse = new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.MousePhysicallyNotOver);
        var clone = new RibbonQuickAccessToolBarCloneEventArgs(target) { CloneInstance = new() };
        var keyTip = new ActivatingKeyTipEventArgs { KeyTipHorizontalOffset = Offset, KeyTipVerticalOffset = -Offset };

        await Assert.That(dismiss.RoutedEvent).IsSameReferenceAs(RibbonControlService.DismissPopupEvent);
        await Assert.That(dismiss.DismissMode).IsEqualTo(RibbonDismissPopupMode.Always);
        await Assert.That(mouse.DismissMode).IsEqualTo(RibbonDismissPopupMode.MousePhysicallyNotOver);
        await Assert.That(clone.RoutedEvent).IsSameReferenceAs(RibbonQuickAccessToolBar.CloneEvent);
        await Assert.That(clone.InstanceToBeCloned).IsSameReferenceAs(target);
        await Assert.That(clone.CloneInstance).IsNotNull();
        await Assert.That(keyTip.RoutedEvent).IsSameReferenceAs(KeyTipService.ActivatingKeyTipEvent);
        await Assert.That(keyTip.KeyTipHorizontalPlacement).IsEqualTo(KeyTipHorizontalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(keyTip.KeyTipVerticalPlacement).IsEqualTo(KeyTipVerticalPlacement.KeyTipCenterAtTargetCenter);
        await Assert.That(keyTip.KeyTipVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(keyTip.PlacementTarget).IsNull();
        await Assert.That(keyTip.KeyTipHorizontalOffset).IsEqualTo(Offset);
        await Assert.That(keyTip.KeyTipVerticalOffset).IsEqualTo(-Offset);
        await Assert.That(() => keyTip.KeyTipHorizontalOffset = double.NaN).Throws<ArgumentException>();
        await Assert.That(() => keyTip.KeyTipVerticalOffset = double.NegativeInfinity).Throws<ArgumentException>();
    }

    /// <summary>Verifies the events reach handlers of their own delegate types with the event data.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EventsReachTypedHandlers()
    {
        var element = new UIElement();
        List<string> seen = [];
        RibbonControlService.AddDismissPopupHandler(element, (_, e) => seen.Add($"dismiss {e.DismissMode}"));
        RibbonQuickAccessToolBar.AddCloneHandler(element, (_, e) => seen.Add($"clone {ReferenceEquals(e.InstanceToBeCloned, element)}"));
        KeyTipService.AddActivatingKeyTipHandler(element, (_, e) => seen.Add($"keytip {e.KeyTipVisibility}"));

        element.RaiseEvent(new RibbonDismissPopupEventArgs(RibbonDismissPopupMode.MousePhysicallyNotOver));
        element.RaiseEvent(new RibbonQuickAccessToolBarCloneEventArgs(element));
        element.RaiseEvent(new ActivatingKeyTipEventArgs { KeyTipVisibility = Visibility.Hidden });

        await Assert.That(seen).IsEquivalentTo(["dismiss MousePhysicallyNotOver", "clone True", "keytip Hidden"]);
    }

    /// <summary>Verifies the commands of the ribbon carry the names and the texts of WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommandsCarryNamesAndTexts()
    {
        RoutedUICommand[] commands =
        [
            RibbonCommands.AddToQuickAccessToolBarCommand,
            RibbonCommands.RemoveFromQuickAccessToolBarCommand,
            RibbonCommands.MinimizeRibbonCommand,
            RibbonCommands.MaximizeRibbonCommand,
            RibbonCommands.ShowQuickAccessToolBarAboveRibbonCommand,
            RibbonCommands.ShowQuickAccessToolBarBelowRibbonCommand,
        ];
        List<string> names = [];
        List<string> texts = [];
        var owners = 0;
        foreach (var command in commands)
        {
            names.Add(command.Name);
            texts.Add(command.Text);
            owners += command.OwnerType == typeof(RibbonCommands) ? 1 : 0;
        }

        await Assert.That(names).IsEquivalentTo(
        [
            "AddToQuickAccessToolBar",
            "RemoveFromQuickAccessToolBar",
            "MinimizeRibbon",
            "MaximizeRibbon",
            "ShowQuickAccessToolBarAboveRibbon",
            "ShowQuickAccessToolBarBelowRibbon",
        ]);
        await Assert.That(texts).IsEquivalentTo(
        [
            "_Add to Quick Access Toolbar",
            "_Remove from Quick Access Toolbar",
            "Mi_nimize the Ribbon",
            "Ma_ximize the Ribbon",
            "_Show Quick Access Toolbar above the Ribbon",
            "_Show Quick Access Toolbar below the Ribbon",
        ]);
        await Assert.That(owners).IsEqualTo(commands.Length);
    }
}
