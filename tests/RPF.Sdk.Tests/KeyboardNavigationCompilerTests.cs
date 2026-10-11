// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies compiler support for WPF keyboard-navigation properties.</summary>
public sealed class KeyboardNavigationCompilerTests
{
    /// <summary>Attached literals, control aliases and style setters retain the correct property owners.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task LiteralsAndSettersCompileToKeyboardNavigationProperties()
    {
        var root = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         KeyboardNavigation.TabNavigation="Cycle"
                         KeyboardNavigation.ControlTabNavigation="Once"
                         KeyboardNavigation.DirectionalNavigation="Contained">
              <UserControl.Resources>
                <Style x:Key="LocalGroup" TargetType="StackPanel">
                  <Setter Property="KeyboardNavigation.TabNavigation" Value="Local" />
                </Style>
              </UserControl.Resources>
              <Button TabIndex="-3" IsTabStop="False" />
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("KeyboardNavigation.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString();

        await Assert.That(generated).Contains("KeyboardNavigation.SetTabNavigation(");
        await Assert.That(generated).Contains("KeyboardNavigationMode.Cycle");
        await Assert.That(generated).Contains("KeyboardNavigation.SetControlTabNavigation(");
        await Assert.That(generated).Contains("KeyboardNavigationMode.Once");
        await Assert.That(generated).Contains("KeyboardNavigation.SetDirectionalNavigation(");
        await Assert.That(generated).Contains("KeyboardNavigationMode.Contained");
        await Assert.That(generated).Contains("KeyboardNavigation.TabNavigationProperty, global::System.Windows.Input.KeyboardNavigationMode.Local");
        await Assert.That(generated).Contains(".TabIndex = -3;");
        await Assert.That(generated).Contains(".IsTabStop = false;");
    }

    /// <summary>An attached property-element binding targets the KeyboardNavigation dependency property.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task AttachedPropertyBindingPreservesInputOwner()
    {
        var root = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Button>
                <KeyboardNavigation.TabIndex><Binding Path="Order" /></KeyboardNavigation.TabIndex>
              </Button>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("KeyboardNavigationBinding.xaml"));
        _ = emitter.Emit(root, null, false);

        await Assert.That(emitter.Statements.ToString()).Contains(
            ".SetBinding(global::System.Windows.Input.KeyboardNavigation.TabIndexProperty,");
    }

    /// <summary>An undefined navigation mode produces a source diagnostic instead of invalid generated C#.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task UndefinedModeIsDiagnosed()
    {
        var root = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         KeyboardNavigation.TabNavigation="Orbit" />
            """);
        var emitter = new XamlEmitter(new("KeyboardNavigationInvalid.xaml"));

        var error = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        await Assert.That(error!.Message).Contains("Keyboard navigation mode must be");
    }
}
