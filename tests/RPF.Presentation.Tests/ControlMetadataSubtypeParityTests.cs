// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises control initialization with the inherited WPF metadata subtype contract enforced.</summary>
public sealed class ControlMetadataSubtypeParityTests
{
    /// <summary>The existing portable tooltip inset.</summary>
    private const double ToolTipPadding = 6;

    /// <summary>Every affected concrete control initializes and keeps the inherited focus callback.</summary>
    /// <param name="name">The concrete control to initialize.</param>
    /// <param name="focusable">The existing default focusability.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Button", true)]
    [Arguments("RepeatButton", true)]
    [Arguments("ToggleButton", true)]
    [Arguments("CheckBox", true)]
    [Arguments("RadioButton", true)]
    [Arguments("MenuItem", true)]
    [Arguments("Slider", true)]
    [Arguments("ProgressBar", false)]
    [Arguments("ToolTip", false)]
    public async Task ControlsRetainFrameworkFocusMetadata(string name, bool focusable)
    {
        var control = CreateControl(name);
        var metadata = UIElement.FocusableProperty.GetMetadata(control);
        var ownerMetadata = UIElement.FocusableProperty.GetMetadata(typeof(UIElement));
        var initial = control.Focusable;
        control.Focusable = !focusable;
        var changed = control.Focusable;
        control.ClearValue(UIElement.FocusableProperty);
        var cleared = control.Focusable;
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(metadata.DefaultValue).IsEqualTo(focusable);
        await Assert.That(metadata.PropertyChangedCallback).IsSameReferenceAs(ownerMetadata.PropertyChangedCallback);
        await Assert.That(initial).IsEqualTo(focusable);
        await Assert.That(changed).IsEqualTo(!focusable);
        await Assert.That(cleared).IsEqualTo(focusable);
        await Assert.That(() => metadata.DefaultValue = !focusable).Throws<InvalidOperationException>();
    }

    /// <summary>
    /// As in WPF, Button overrides the enabled metadata with framework metadata of its own, which follows the enabled state for
    /// IsDefaulted, and keeps the enabled default.
    /// </summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonOverridesTheEnabledMetadataWithFrameworkMetadata()
    {
        var metadata = UIElement.IsEnabledProperty.GetMetadata(new Button());
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That((bool)metadata.DefaultValue).IsTrue();
        await Assert.That(metadata.PropertyChangedCallback).IsNotNull();
    }

    /// <summary>Both command-source overrides preserve the inherited enabled callback and core coercion.</summary>
    /// <param name="menuItem">Whether to use a menu item rather than a repeat button, a button base that adds no metadata of its own.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CommandSourcesRetainUiEnabledMetadata(bool menuItem)
    {
        Control control = menuItem ? new MenuItem() : new RepeatButton();
        var metadata = UIElement.IsEnabledProperty.GetMetadata(control);
        var ownerMetadata = UIElement.IsEnabledProperty.GetMetadata(typeof(UIElement));
        var initial = control.IsEnabled;
        control.IsEnabled = false;
        var disabled = control.IsEnabled;
        control.ClearValue(UIElement.IsEnabledProperty);
        var cleared = control.IsEnabled;
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That((bool)metadata.DefaultValue).IsTrue();
        await Assert.That(metadata.PropertyChangedCallback).IsSameReferenceAs(ownerMetadata.PropertyChangedCallback);
        await Assert.That(metadata.CoerceValueCallback).IsSameReferenceAs(ownerMetadata.CoerceValueCallback);
        await Assert.That(initial).IsTrue();
        await Assert.That(disabled).IsFalse();
        await Assert.That(cleared).IsTrue();
        await Assert.That(() => metadata.CoerceValueCallback = null).Throws<InvalidOperationException>();
    }

    /// <summary>The tooltip inset override retains the control's parent-measure invalidation option.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ToolTipPaddingRetainsFrameworkOptions()
    {
        var toolTip = new ToolTip();
        var metadata = Control.PaddingProperty.GetMetadata(toolTip);
        var expected = new Thickness(ToolTipPadding);
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(FrameworkPropertyMetadata));
        await Assert.That(((FrameworkPropertyMetadata)metadata).AffectsParentMeasure).IsTrue();
        await Assert.That(metadata.DefaultValue).IsEqualTo(expected);
        await Assert.That(toolTip.Padding).IsEqualTo(expected);
        await Assert.That(() => metadata.DefaultValue = default(Thickness)).Throws<InvalidOperationException>();
    }

    /// <summary>Constructs real controls to exercise their entire initializer chain.</summary>
    /// <param name="name">The requested control.</param>
    /// <returns>The initialized control.</returns>
    private static Control CreateControl(string name) => name switch
    {
        "Button" => new Button(),
        "RepeatButton" => new RepeatButton(),
        "ToggleButton" => new ToggleButton(),
        "CheckBox" => new CheckBox(),
        "RadioButton" => new RadioButton(),
        "MenuItem" => new MenuItem(),
        "Slider" => new Slider(),
        "ProgressBar" => new ProgressBar(),
        "ToolTip" => new ToolTip(),
        _ => throw new ArgumentException("Unknown control.", nameof(name)),
    };
}
