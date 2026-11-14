// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Reflection;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a container knows the item it is linked to, and an element can name another one to answer for its position in a set.</summary>
public sealed class ItemContainerLinkTests
{
    /// <summary>The side of the area the controls are laid out in.</summary>
    private const double Available = 300;

    /// <summary>A position in a set.</summary>
    private const int Position = 3;

    /// <summary>The size of a set.</summary>
    private const int SetSize = 7;

    /// <summary>The value of a position or a size that was not given.</summary>
    private const int Unset = -1;

    /// <summary>Verifies a container is linked to its item while it is in use, whether it was generated or is the item itself.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContainerIsLinkedToItsItemWhileItIsInUse()
    {
        var link = (DependencyProperty)typeof(ItemContainerGenerator)
            .GetField("ItemForItemContainerProperty", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)!;
        var own = new ListBoxItem();
        var data = new Button();
        var list = new ListBox();
        _ = list.Items.Add(data);
        _ = list.Items.Add(own);
        list.Measure(new(Available, Available));
        list.Arrange(new(0, 0, Available, Available));
        var generated = list.ItemContainerGenerator.ContainerFromIndex(0)!;
        var wrapper = list.ItemContainerGenerator.ContainerFromIndex(1)!;
        var linked = (generated.GetValue(link), wrapper.GetValue(link));

        list.Items.Clear();
        list.Measure(new(Available, Available));

        await Assert.That(generated).IsNotSameReferenceAs(data);
        await Assert.That(linked.Item1).IsSameReferenceAs(data);
        await Assert.That(linked.Item2).IsSameReferenceAs(own);
        await Assert.That(generated.GetValue(link)).IsNull();
        await Assert.That(wrapper.GetValue(link)).IsNull();
    }

    /// <summary>Verifies the peer of an element asks the controller the element names, unless the element has a position and a size of its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PeerAsksTheControllerOfTheSetPosition()
    {
        var controller = new Button();
        AutomationProperties.SetPositionInSet(controller, Position);
        AutomationProperties.SetSizeOfSet(controller, SetSize);
        var element = new Button();
        var property = typeof(UIElement).GetProperty("PositionAndSizeOfSetController", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var peer = UIElementAutomationPeer.CreatePeerForElement(element)!;
        var without = (peer.GetPositionInSet(), peer.GetSizeOfSet());

        property.SetValue(element, controller);
        var asked = (peer.GetPositionInSet(), peer.GetSizeOfSet());
        AutomationProperties.SetPositionInSet(element, 1);
        var own = peer.GetPositionInSet();
        element.ClearValue(AutomationProperties.PositionInSetProperty);
        property.SetValue(element, null);

        await Assert.That(without).IsEqualTo((Unset, Unset));
        await Assert.That(asked).IsEqualTo((Position, SetSize));
        await Assert.That(own).IsEqualTo(1);
        await Assert.That(peer.GetPositionInSet()).IsEqualTo(Unset);
        await Assert.That(property.GetValue(element)).IsNull();
    }
}
#endif
