// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Data;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the ribbon separator.</summary>
public sealed class RibbonSeparatorTests
{
    /// <summary>The label of the separator.</summary>
    private const string Label = "Recent";

    /// <summary>An automation name.</summary>
    private const string AutomationName = "Recent documents";

    /// <summary>Verifies the separator shares the label and the ribbon property of the ribbon control service and starts without either.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LabelAndRibbonAreTheServiceProperties()
    {
        var separator = new RibbonSeparator();
        var unlabeled = separator.Label;
        separator.Label = Label;

        await Assert.That(RibbonSeparator.LabelProperty).IsSameReferenceAs(RibbonControlService.LabelProperty);
        await Assert.That(RibbonSeparator.RibbonProperty).IsSameReferenceAs(RibbonControlService.RibbonProperty);
        await Assert.That(unlabeled).IsNull();
        await Assert.That(RibbonControlService.GetLabel(separator)).IsEqualTo(Label);
        await Assert.That(separator.Ribbon).IsNull();
        await Assert.That(separator.Focusable).IsFalse();
    }

    /// <summary>Verifies the automation peer is named after the label unless the separator has an automation name, and reports the type of the separator.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerIsNamedAfterTheLabel()
    {
        var separator = new RibbonSeparator { Label = Label };
        var peer = UIElementAutomationPeer.CreatePeerForElement(separator)!;
        var labeled = peer.GetName();
        AutomationProperties.SetName(separator, AutomationName);
        var named = new RibbonSeparatorAutomationPeer(separator).GetName();

        await Assert.That(peer).IsTypeOf<RibbonSeparatorAutomationPeer>();
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonSeparator));
        await Assert.That(new RibbonSeparatorAutomationPeer(new LabeledSeparator()).GetClassName()).IsEqualTo(nameof(LabeledSeparator));
        await Assert.That(labeled).IsEqualTo(Label);
        await Assert.That(named).IsEqualTo(AutomationName);
    }

    /// <summary>Verifies the separator takes the shared size scope of its visual parent through a binding, and lets go of it when it leaves.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorTakesTheSharedSizeScopeOfItsVisualParent()
    {
        var scopeProperty = (DependencyProperty)typeof(DefinitionBase)
            .GetField("PrivateSharedSizeScopeProperty", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)!;
        var host = new StackPanel();
        Grid.SetIsSharedSizeScope(host, true);
        var separator = new RibbonSeparator();
        _ = host.Children.Add(separator);
        var bound = BindingOperations.GetBindingExpression(separator, scopeProperty);
        var scope = separator.GetValue(scopeProperty);
        host.Children.Remove(separator);

        await Assert.That(scope).IsNotNull();
        await Assert.That(scope).IsSameReferenceAs(host.GetValue(scopeProperty));
        await Assert.That(bound?.ParentBinding.Source).IsSameReferenceAs(host);
        await Assert.That(bound?.ParentBinding.Mode).IsEqualTo(BindingMode.OneWay);
        await Assert.That(BindingOperations.GetBindingExpression(separator, scopeProperty)).IsNull();
        await Assert.That(separator.GetValue(scopeProperty)).IsNull();
    }

    /// <summary>A separator of a derived type.</summary>
    private sealed class LabeledSeparator : RibbonSeparator;
}
