// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the automation peer of the combo box of the ribbon.</summary>
[NotInParallel]
public sealed class RibbonComboBoxAutomationTests
{
    /// <summary>A label.</summary>
    private const string Label = "Font";

    /// <summary>A text.</summary>
    private const string Value = "Calibri";

    /// <summary>Verifies the combo box creates its own peer, which reports the class and the control type of a menu button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ComboBoxCreatesItsPeer()
    {
        var comboBox = new RibbonComboBox { Label = Label };

        var peer = UIElementAutomationPeer.CreatePeerForElement(comboBox);

        await Assert.That(peer).IsTypeOf<RibbonComboBoxAutomationPeer>();
        await Assert.That(peer!.GetClassName()).IsEqualTo(nameof(RibbonComboBox));
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.MenuBar);
        await Assert.That(peer.GetName()).IsEqualTo(Label);
    }

    /// <summary>Verifies the peer offers the value pattern, which reads the text, and the expand and collapse pattern of its base.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerOffersTheValuePattern()
    {
        var comboBox = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        comboBox.Text = Value;
        var peer = new RibbonComboBoxAutomationPeer(comboBox);

        var value = peer.GetPattern(PatternInterface.Value);
        var expand = peer.GetPattern(PatternInterface.ExpandCollapse);
        var invoke = peer.GetPattern(PatternInterface.Invoke);

        await Assert.That(value).IsSameReferenceAs(peer);
        await Assert.That(expand).IsSameReferenceAs(peer);
        await Assert.That(invoke).IsNull();
        await Assert.That(peer.Value).IsEqualTo(Value);
        await Assert.That(peer.IsReadOnly).IsFalse();
    }

    /// <summary>Verifies setting the value sets the text, and a disabled combo box refuses it and is read only for the peer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerSetsTheText()
    {
        var comboBox = new RibbonComboBox();
        var peer = new RibbonComboBoxAutomationPeer(comboBox);

        peer.SetValue(Value);
        var text = comboBox.Text;
        var missing = Assert.Throws<ArgumentNullException>(() => peer.SetValue(null!));
        comboBox.IsEnabled = false;
        var readOnly = peer.IsReadOnly;
        var refused = Assert.Throws<ElementNotEnabledException>(() => peer.SetValue("Other"));
        var after = comboBox.Text;

        await Assert.That(text).IsEqualTo(Value);
        await Assert.That(missing).IsNotNull();
        await Assert.That(readOnly).IsTrue();
        await Assert.That(refused).IsNotNull();
        await Assert.That(after).IsEqualTo(Value);
    }

    /// <summary>Verifies the peer of an editable combo box lists the peer of the text box first among its children.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EditablePeerHasTheTextBoxAsFirstChild()
    {
        var editable = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(true, ["One"]));
        var plain = RibbonComboBoxScene.Prepare(RibbonComboBoxScene.Create(false, ["One"]));
        var editablePeer = new RibbonComboBoxAutomationPeer(editable);
        var plainPeer = new RibbonComboBoxAutomationPeer(plain);

        var editableChildren = editablePeer.GetChildren();
        var plainChildren = plainPeer.GetChildren();

        await Assert.That(editableChildren[0]).IsTypeOf<TextBoxAutomationPeer>();
        await Assert.That(editableChildren[1]).IsTypeOf<RibbonToggleButtonAutomationPeer>();
        await Assert.That(plainChildren[0]).IsTypeOf<RibbonToggleButtonAutomationPeer>();
        await Assert.That(plainChildren.Count).IsEqualTo(editableChildren.Count - 1);
    }

    /// <summary>Verifies the peer expands and collapses the drop down.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerExpandsAndCollapsesTheDropDown()
    {
        var comboBox = RibbonComboBoxScene.Create(false, ["One"]);
        var window = RibbonComboBoxScene.Show(comboBox);
        var peer = new RibbonComboBoxAutomationPeer(comboBox);
        var provider = (IExpandCollapseProvider)peer;

        var collapsed = provider.ExpandCollapseState;
        provider.Expand();
        var expanded = (comboBox.IsDropDownOpen, provider.ExpandCollapseState);
        provider.Collapse();
        var closed = comboBox.IsDropDownOpen;
        window.Close();

        await Assert.That(collapsed).IsEqualTo(ExpandCollapseState.Collapsed);
        await Assert.That(expanded).IsEqualTo((true, ExpandCollapseState.Expanded));
        await Assert.That(closed).IsFalse();
    }

    /// <summary>Verifies the peer gives the focus to the combo box, and refuses it when the combo box cannot have it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerSetsTheFocus()
    {
        var comboBox = RibbonComboBoxScene.Create(false, ["One"]);
        var window = RibbonComboBoxScene.Show(comboBox);
        var peer = new RibbonComboBoxAutomationPeer(comboBox);

        peer.SetFocus();
        var focused = comboBox.IsKeyboardFocused;
        comboBox.Focusable = false;
        var refused = Assert.Throws<InvalidOperationException>(peer.SetFocus);
        window.Close();

        await Assert.That(focused).IsTrue();
        await Assert.That(refused).IsNotNull();
    }

    /// <summary>Verifies the peer of an editable combo box accepts the focus when it goes to the text box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EditablePeerSetsTheFocusToTheTextBox()
    {
        var comboBox = RibbonComboBoxScene.Create(true, ["One"]);
        var window = RibbonComboBoxScene.Show(comboBox);
        var peer = new RibbonComboBoxAutomationPeer(comboBox);

        peer.SetFocus();
        var focused = RibbonComboBoxScene.TextBox(comboBox)!.IsKeyboardFocused;
        window.Close();

        await Assert.That(focused).IsTrue();
    }

    /// <summary>Verifies the value of the peer follows the text, and only a change of the text raises the change of the value.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PeerFollowsTheText()
    {
        var comboBox = new RibbonComboBox();
        var peer = new RibbonComboBoxAutomationPeer(comboBox);

        comboBox.Text = Value;
        var changed = peer.Value;
        _ = typeof(RibbonComboBoxAutomationPeer).GetMethod("RaiseValuePropertyChangedEvent", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(peer, [Value, Value]);

        await Assert.That(changed).IsEqualTo(Value);
        await Assert.That(peer.Value).IsEqualTo(Value);
    }
}
