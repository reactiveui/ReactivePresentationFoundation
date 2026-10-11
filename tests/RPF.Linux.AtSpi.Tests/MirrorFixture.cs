// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>A small window of controls, mirrored by a <see cref="TreeMirror"/> with no backend attached.</summary>
internal sealed class MirrorFixture : IPeerRootSource, IDisposable
{
    /// <summary>The text in the text box.</summary>
    internal const string TextBoxText = "Hello world. Second sentence.";

    /// <summary>The smallest value of the slider.</summary>
    internal const double SliderMinimum = 0;

    /// <summary>The largest value of the slider.</summary>
    internal const double SliderMaximum = 10;

    /// <summary>The value the slider starts at.</summary>
    internal const double SliderValue = 3;

    /// <summary>The number of controls in the window.</summary>
    internal const int ControlCount = 4;

    /// <summary>Initializes a new instance of the <see cref="MirrorFixture"/> class. It must run on the UI thread.</summary>
    /// <param name="backend">The backend that receives the events, or null.</param>
    private MirrorFixture(IAccessibilityBackend? backend)
    {
        Panel = new();
        Button = new() { Content = "Save" };
        CheckBox = new() { Content = "Remember me", IsChecked = true };
        TextBox = new() { Text = TextBoxText };
        Slider = new() { Minimum = SliderMinimum, Maximum = SliderMaximum, Value = SliderValue };
        _ = Panel.Children.Add(Button);
        _ = Panel.Children.Add(CheckBox);
        _ = Panel.Children.Add(TextBox);
        _ = Panel.Children.Add(Slider);
        Window = new() { Title = "Main", Content = Panel, Visibility = Visibility.Visible };
        Store = new(backend);
    }

    /// <summary>Gets the panel holding the controls.</summary>
    internal StackPanel Panel { get; }

    /// <summary>Gets the button.</summary>
    internal Button Button { get; }

    /// <summary>Gets the check box.</summary>
    internal CheckBox CheckBox { get; }

    /// <summary>Gets the text box.</summary>
    internal TextBox TextBox { get; }

    /// <summary>Gets the slider.</summary>
    internal Slider Slider { get; }

    /// <summary>Gets the window.</summary>
    internal Window Window { get; }

    /// <summary>Gets the nodes.</summary>
    internal NodeStore Store { get; }

    /// <summary>Gets the mirror, which is created by <see cref="Create"/>.</summary>
    internal TreeMirror Mirror { get; private set; } = null!;

    /// <inheritdoc/>
    public void CollectRoots(List<AutomationPeer> roots) => roots.Add(UIElementAutomationPeer.CreatePeerForElement(Window)!);

    /// <inheritdoc/>
    public void Dispose() => Mirror.Dispose();

    /// <summary>Builds the controls and mirrors them. It must run on the UI thread.</summary>
    /// <param name="backend">The backend that receives the events, or null for none.</param>
    /// <returns>The fixture.</returns>
    internal static MirrorFixture Create(IAccessibilityBackend? backend = null)
    {
        var fixture = new MirrorFixture(backend);
        fixture.Mirror = new(fixture.Store, Dispatcher.CurrentDispatcher, fixture, new AccessibilityOptions());
        fixture.Mirror.Start("Test app");
        return fixture;
    }

    /// <summary>Finds the first node with a control type, searching the tree in order.</summary>
    /// <param name="type">The control type.</param>
    /// <returns>The slot, or -1.</returns>
    internal int Find(AutomationControlType type) => Find(NodeStore.RootSlot, type);

    /// <summary>Finds the first node below a node with a control type.</summary>
    /// <param name="slot">The node to search from.</param>
    /// <param name="type">The control type.</param>
    /// <returns>The slot, or -1.</returns>
    private int Find(int slot, AutomationControlType type)
    {
        if (Store.At(slot).ControlType == type && (Store.At(slot).Flags & AccessibleNodeFlags.Application) == 0)
        {
            return slot;
        }

        foreach (var child in Store.At(slot).Children)
        {
            var found = Find(child, type);
            if (found >= 0)
            {
                return found;
            }
        }

        return -1;
    }
}
