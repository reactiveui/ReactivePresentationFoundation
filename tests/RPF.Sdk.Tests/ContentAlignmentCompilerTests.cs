// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies content alignment literals, styles, bindings and template storage.</summary>
public sealed class ContentAlignmentCompilerTests
{
    /// <summary>Both alignment properties use the actual alignment enumeration identities.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AlignmentLiteralsBindingsAndTemplateValuesCompile()
    {
        var element = XamlDocument.Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         HorizontalContentAlignment="Right" VerticalContentAlignment="Bottom">
              <UserControl.Resources>
                <Style x:Key="Aligned" TargetType="ContentControl">
                  <Setter Property="HorizontalContentAlignment" Value="Center" />
                  <Setter Property="VerticalContentAlignment" Value="Stretch" />
                </Style>
                <ControlTemplate x:Key="ContentTemplate" TargetType="ContentControl">
                  <ContentControl HorizontalContentAlignment="Left" VerticalContentAlignment="Top">
                    <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"
                                      VerticalAlignment="{TemplateBinding VerticalContentAlignment}" />
                  </ContentControl>
                </ControlTemplate>
              </UserControl.Resources>
              <ContentControl HorizontalContentAlignment="{Binding Horizontal}" VerticalContentAlignment="{Binding Vertical}" />
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("Alignment.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(".HorizontalContentAlignment = global::System.Windows.HorizontalAlignment.Right;");
        await Assert.That(generated).Contains(".VerticalContentAlignment = global::System.Windows.VerticalAlignment.Bottom;");
        await Assert.That(generated).Contains("HorizontalContentAlignmentProperty, global::System.Windows.HorizontalAlignment.Center");
        await Assert.That(generated).Contains("VerticalContentAlignmentProperty, global::System.Windows.VerticalAlignment.Stretch");
        await Assert.That(generated).Contains(".SetTemplateValue(global::System.Windows.Controls.ContentControl.HorizontalContentAlignmentProperty,");
        await Assert.That(generated).Contains(".SetTemplateValue(global::System.Windows.Controls.ContentControl.VerticalContentAlignmentProperty,");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"HorizontalContentAlignment\")");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"VerticalContentAlignment\")");
        await Assert.That(generated).Contains(".SetBinding(\"HorizontalContentAlignment\",");
        await Assert.That(generated).Contains(".SetBinding(\"VerticalContentAlignment\",");
    }
}
