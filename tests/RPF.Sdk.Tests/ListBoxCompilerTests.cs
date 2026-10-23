// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies selection containers and bindings in list markup.</summary>
public sealed class ListBoxCompilerTests
{
    /// <summary>Compiles explicit items, selection mode and selected-index binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ListMarkupAcceptsSelectionAndExplicitContainers()
    {
        var element = XamlDocument.Parse("""
            <ListBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                     SelectionMode="Extended" SelectedIndex="{Binding ActiveIndex, Mode=TwoWay}">
              <ListBoxItem IsSelected="True" Selected="OnSelected" Unselected="OnUnselected"><TextBlock Text="First" /></ListBoxItem>
              <ListBoxItem Content="Second" />
            </ListBox>
            """);
        var emitter = new XamlEmitter(new("ListBox.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("global::System.Windows.Controls.SelectionMode.Extended");
        await Assert.That(generated).Contains(".Items.Add(");
        await Assert.That(generated).Contains("SetBinding(\"SelectedIndex\", ");
        await Assert.That(generated).Contains(".Selected +=");
        await Assert.That(generated).Contains(".Unselected +=");
    }
}
