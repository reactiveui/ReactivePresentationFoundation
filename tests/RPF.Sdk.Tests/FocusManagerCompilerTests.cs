// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies compiler support for WPF logical-focus scopes and focus visuals.</summary>
public sealed class FocusManagerCompilerTests
{
    /// <summary>Scope literals and focus visual resources retain their canonical WPF owners and types.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ScopeAndFocusVisualResourcesCompile()
    {
        var root = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <UserControl.Resources>
                <Style x:Key="KeyboardCue" TargetType="Control">
                  <Setter Property="Template">
                    <Setter.Value>
                      <ControlTemplate TargetType="Control">
                        <Border BorderBrush="Cyan" BorderThickness="2" />
                      </ControlTemplate>
                    </Setter.Value>
                  </Setter>
                </Style>
              </UserControl.Resources>
              <StackPanel FocusManager.IsFocusScope="True">
                <Button FocusVisualStyle="{StaticResource KeyboardCue}" />
              </StackPanel>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("FocusManager.xaml"));
        _ = emitter.Emit(root, null, false);
        var generated = emitter.Statements.ToString() + emitter.DeferredStatements;

        await Assert.That(generated).Contains("new global::System.Windows.Style { TargetType = typeof(global::System.Windows.Controls.Control) }");
        await Assert.That(generated).Contains("FocusManager.SetIsFocusScope(");
        await Assert.That(generated).Contains(".FocusVisualStyle = (global::System.Windows.Style)");
    }

    /// <summary>A logical focused-element binding targets FocusManager's attached dependency property.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FocusedElementBindingPreservesInputOwner()
    {
        var root = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <StackPanel>
                <FocusManager.FocusedElement><Binding Path="RememberedTarget" /></FocusManager.FocusedElement>
              </StackPanel>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("FocusManagerBinding.xaml"));
        _ = emitter.Emit(root, null, false);

        await Assert.That(emitter.Statements.ToString()).Contains(
            ".SetBinding(global::System.Windows.Input.FocusManager.FocusedElementProperty,");
    }
}
