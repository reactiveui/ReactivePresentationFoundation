// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies native control focus defaults and dependency-property precedence.</summary>
public sealed class ControlFocusDefaultTests
{
    /// <summary>Concrete controls retain their probed Microsoft WPF focus defaults.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ConcreteControlsUseNativeFocusableDefaults()
    {
        await Assert.That(new Border().Focusable).IsFalse();
        await Assert.That(new Button().Focusable).IsTrue();
        await Assert.That(new CheckBox().Focusable).IsTrue();
        await Assert.That(new ComboBox().Focusable).IsTrue();
        await Assert.That(new ContentControl().Focusable).IsTrue();
        await Assert.That(new ContentPresenter().Focusable).IsFalse();
        await Assert.That(new Control().Focusable).IsTrue();
        await Assert.That(new Expander().Focusable).IsTrue();
        await Assert.That(new Grid().Focusable).IsFalse();
        await Assert.That(new Image().Focusable).IsFalse();
        await Assert.That(new ItemsControl().Focusable).IsTrue();
        await Assert.That(new Label().Focusable).IsFalse();
        await Assert.That(new ToggleButton().Focusable).IsTrue();
        await Assert.That(new ProgressBar().Focusable).IsFalse();
        await Assert.That(new RadioButton().Focusable).IsTrue();
        await Assert.That(new RichTextBox().Focusable).IsTrue();
        await Assert.That(new ScrollViewer().Focusable).IsTrue();
        await Assert.That(new Slider().Focusable).IsTrue();
        await Assert.That(new StackPanel().Focusable).IsFalse();
        await Assert.That(new TextBlock().Focusable).IsFalse();
        await Assert.That(new TextBox().Focusable).IsTrue();
        await Assert.That(new UserControl().Focusable).IsFalse();
        await Assert.That(new WrapPanel().Focusable).IsFalse();
        await Assert.That(new FrameworkElement().Focusable).IsFalse();
        await Assert.That(new Window().Focusable).IsTrue();
    }

    /// <summary>A style can make a control nonfocusable despite its native true default.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task StyleCanOverrideConstructorFocusableDefault()
    {
        var button = new Button();
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        button.Style = style;
        await Assert.That(button.Focusable).IsFalse();
    }

    /// <summary>An explicit local false wins, and clearing it restores the native default.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task LocalFocusableFalseCanBeClearedToNativeDefault()
    {
        var button = new Button { Focusable = false };
        await Assert.That(button.Focusable).IsFalse();
        button.ClearValue(UIElement.FocusableProperty);
        await Assert.That(button.Focusable).IsTrue();
    }
}
