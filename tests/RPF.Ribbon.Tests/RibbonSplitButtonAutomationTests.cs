// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the automation peer of the split button of the ribbon.</summary>
[NotInParallel]
public sealed class RibbonSplitButtonAutomationTests
{
    /// <summary>A label.</summary>
    private const string Label = "Paste";

    /// <summary>Verifies the peer is created for the button and is a split button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ButtonCreatesItsPeer()
    {
        var button = new RibbonSplitButton { Label = Label };

        var peer = UIElementAutomationPeer.CreatePeerForElement(button);

        await Assert.That(peer).IsTypeOf<RibbonSplitButtonAutomationPeer>();
        await Assert.That(peer!.GetAutomationControlType()).IsEqualTo(AutomationControlType.SplitButton);
        await Assert.That(peer.GetClassName()).IsEqualTo(nameof(RibbonSplitButton));
    }

    /// <summary>Verifies a button that is not checkable offers the invoke pattern and a checkable one offers the toggle pattern.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PatternDependsOnCheckable()
    {
        var button = new RibbonSplitButton { Label = Label };
        var peer = new RibbonSplitButtonAutomationPeer(button);

        var plain = (peer.GetPattern(PatternInterface.Invoke), peer.GetPattern(PatternInterface.Toggle));
        button.IsCheckable = true;
        var checkable = (peer.GetPattern(PatternInterface.Invoke), peer.GetPattern(PatternInterface.Toggle));

        await Assert.That(plain.Item1).IsSameReferenceAs(peer);
        await Assert.That(plain.Item2).IsNull();
        await Assert.That(checkable.Item1).IsNull();
        await Assert.That(checkable.Item2).IsSameReferenceAs(peer);
    }

    /// <summary>Verifies invoking the peer clicks the header button, and a checkable button refuses it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvokeClicksTheHeaderButton()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label });
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var peer = new RibbonSplitButtonAutomationPeer(button);

        ((IInvokeProvider)peer).Invoke();
        _ = RibbonMenuScene.PumpUntil(() => clicks > 0);
        button.IsCheckable = true;
        var refused = Assert.Throws<InvalidOperationException>(() => ((IInvokeProvider)peer).Invoke());

        await Assert.That(clicks).IsEqualTo(1);
        await Assert.That(refused).IsNotNull();
    }

    /// <summary>Verifies toggling through the peer checks the button, and a button that is not checkable refuses it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleChecksTheButton()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label });
        var peer = new RibbonSplitButtonAutomationPeer(button);
        var refused = Assert.Throws<InvalidOperationException>(() => ((IToggleProvider)peer).Toggle());
        button.IsCheckable = true;
        _ = button.ApplyTemplate();

        var before = ((IToggleProvider)peer).ToggleState;
        ((IToggleProvider)peer).Toggle();
        var after = ((IToggleProvider)peer).ToggleState;

        await Assert.That(refused).IsNotNull();
        await Assert.That(before).IsEqualTo(ToggleState.Off);
        await Assert.That(after).IsEqualTo(ToggleState.On);
    }

    /// <summary>Verifies a disabled button refuses invoke and toggle.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DisabledButtonRefusesThePatterns()
    {
        var button = Prepare(new RibbonSplitButton { Label = Label, IsEnabled = false });
        var peer = new RibbonSplitButtonAutomationPeer(button);

        var invoke = Assert.Throws<ElementNotEnabledException>(() => ((IInvokeProvider)peer).Invoke());
        var toggle = Assert.Throws<ElementNotEnabledException>(() => ((IToggleProvider)peer).Toggle());

        await Assert.That(invoke).IsNotNull();
        await Assert.That(toggle).IsNotNull();
    }

    /// <summary>Gives a split button its default style and builds the visual tree of its template.</summary>
    /// <param name="button">The split button.</param>
    /// <returns>The same button, with its template applied.</returns>
    private static RibbonSplitButton Prepare(RibbonSplitButton button)
    {
        button.UpdateDefaultStyle();
        _ = button.ApplyTemplate();
        return button;
    }
}
