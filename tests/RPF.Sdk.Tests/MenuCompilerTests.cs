// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies nested desktop menu markup emits genuine control construction and event binding.</summary>
public sealed class MenuCompilerTests
{
    /// <summary>Compiles nested item collections, checkable properties and submenu events.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NestedMenuItemsAndEventsCompile()
    {
        var source = XamlDocument.Parse("""
            <Menu xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <MenuItem Header="File" SubmenuOpened="OnOpened" SubmenuClosed="OnClosed">
                <MenuItem Header="Pin" IsCheckable="True" IsChecked="True" StaysOpenOnClick="True" Click="OnClick" />
                <Separator />
                <MenuItem Header="Recent" IsSubmenuOpen="False"><MenuItem Header="Document" /></MenuItem>
              </MenuItem>
            </Menu>
            """);
        var emitter = new XamlEmitter(new("Menu.xaml"));
        _ = emitter.Emit(source, null, false);
        var statements = emitter.Statements.ToString();
        await Assert.That(statements).Contains("new global::System.Windows.Controls.Menu()");
        await Assert.That(statements).Contains("new global::System.Windows.Controls.MenuItem()");
        await Assert.That(statements).Contains(".Items.Add(");
        await Assert.That(statements).Contains(".IsCheckable = true;");
        await Assert.That(statements).Contains(".StaysOpenOnClick = true;");
        await Assert.That(statements).Contains(".SubmenuOpened +=");
        await Assert.That(statements).Contains(".SubmenuClosed +=");
    }

    /// <summary>Compiles ordinary command bindings and their exact source parameters.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SharedCommandBindingsAndParametersCompile()
    {
        const int ExpectedBindingSegments = 3;
        const string CommandBinding = "SetBinding(\"Command\", new global::System.Windows.Data.Binding(\"SharedCommand\"));";
        var source = XamlDocument.Parse("""
            <DockPanel xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Menu DockPanel.Dock="Top">
                <MenuItem Header="File">
                  <MenuItem Header="Open" Command="{Binding SharedCommand}" CommandParameter="menu" />
                </MenuItem>
              </Menu>
              <Button Content="Open" Command="{Binding SharedCommand}" CommandParameter="button" />
            </DockPanel>
            """);
        var emitter = new XamlEmitter(new("Commands.xaml"));
        _ = emitter.Emit(source, null, false);
        var statements = emitter.Statements.ToString();
        await Assert.That(statements.Split(CommandBinding).Length).IsEqualTo(ExpectedBindingSegments);
        await Assert.That(statements).Contains(".CommandParameter = \"menu\";");
        await Assert.That(statements).Contains(".CommandParameter = \"button\";");
    }
}
