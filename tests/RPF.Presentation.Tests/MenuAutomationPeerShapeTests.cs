// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the declaration and the children of <see cref="MenuAutomationPeer"/> against WPF.</summary>
[NotInParallel]
public sealed class MenuAutomationPeerShapeTests
{
    /// <summary>The layout extent of the menu.</summary>
    private const double Extent = 400;

    /// <summary>The number of menu items.</summary>
    private const int ItemCount = 2;

    /// <summary>The text measurer that was registered before the test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Registers a measurer with fixed text dimensions for the menu item templates.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FixedTextMeasurer();
    }

    /// <summary>Restores the text measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The peer derives from the framework element peer, declares WPF's overrides and implements no extra pattern interface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclarationMatchesWpf()
    {
        var type = typeof(MenuAutomationPeer);
        const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var methods = type.GetMethods(Declared);
        var names = new List<string>(methods.Length);
        foreach (var method in methods)
        {
            if (method.IsFamily || method.IsPublic)
            {
                names.Add(method.Name);
            }
        }

        names.Sort(StringComparer.Ordinal);

        await Assert.That(type.BaseType).IsEqualTo(typeof(FrameworkElementAutomationPeer));
        await Assert.That(typeof(IItemContainerProvider).IsAssignableFrom(type)).IsFalse();
        await Assert.That(string.Join(";", names)).IsEqualTo("GetAutomationControlTypeCore;GetClassNameCore;IsContentElementCore");
    }

    /// <summary>The peer reports the menu control type and class name, is not a content element and exposes no item container pattern.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertiesMatchWpf()
    {
        var peer = (MenuAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(new Menu())!;

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Menu);
        await Assert.That(peer.GetClassName()).IsEqualTo("Menu");
        await Assert.That(peer.IsContentElement()).IsFalse();
        await Assert.That(peer.IsControlElement()).IsTrue();
        await Assert.That(peer.GetPattern(PatternInterface.ItemContainer)).IsNull();
    }

    /// <summary>The children are the peers of the menu items found in the visual tree, in order, as WPF exposes them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildrenAreTheMenuItemPeers()
    {
        var menu = new Menu();
        var first = new MenuItem { Header = "File" };
        var second = new MenuItem { Header = "Edit" };
        _ = menu.Items.Add(first);
        _ = menu.Items.Add(second);
        menu.Measure(new(Extent, Extent));
        menu.Arrange(new(0, 0, Extent, Extent));
        var peer = UIElementAutomationPeer.CreatePeerForElement(menu)!;
        var children = peer.GetChildren();

        await Assert.That(children?.Count).IsEqualTo(ItemCount);
        await Assert.That(children![0]).IsSameReferenceAs(UIElementAutomationPeer.CreatePeerForElement(first));
        await Assert.That(children[1]).IsSameReferenceAs(UIElementAutomationPeer.CreatePeerForElement(second));
        await Assert.That(children[0]).IsTypeOf<MenuItemAutomationPeer>();
        await Assert.That(children[0].GetParent()).IsSameReferenceAs(peer);
    }

    /// <summary>A menu with no items has no children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyMenuHasNoChildren()
    {
        var menu = new Menu();
        menu.Measure(new(Extent, Extent));
        menu.Arrange(new(0, 0, Extent, Extent));
        var children = UIElementAutomationPeer.CreatePeerForElement(menu)!.GetChildren();

        await Assert.That(children is null || children.Count == 0).IsTrue();
    }

    /// <summary>Supplies fixed text dimensions.</summary>
    private sealed class FixedTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }
}
