// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies UniformGrid construction and property bindings in XAML.</summary>
public sealed class UniformGridXamlTests
{
    /// <summary>Emits UniformGrid dimension literals, a Rows binding, and child elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UniformGridEmitsDimensionsBindingAndChildren()
    {
        var element = XamlDocument.Parse("""
            <UniformGrid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         Rows="2" Columns="3" FirstColumn="1">
              <Border />
              <Border />
              <Border />
            </UniformGrid>
            """);
        var emitter = new XamlEmitter(new("UniformGrid.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();

        await Assert.That(generated).Contains("new global::System.Windows.Controls.Primitives.UniformGrid()");
        await Assert.That(generated).Contains(".Rows = 2;");
        await Assert.That(generated).Contains(".Columns = 3;");
        await Assert.That(generated).Contains(".FirstColumn = 1;");
        await Assert.That(generated).Contains(".Children.Add(");
    }

    /// <summary>Resolves a Rows binding to the UniformGrid dependency property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UniformGridRowsBindingResolvesDependencyProperty()
    {
        var element = XamlDocument.Parse("""
            <UniformGrid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         Rows="{Binding RowCount}" />
            """);
        var emitter = new XamlEmitter(new("UniformGridBinding.xaml"));
        _ = emitter.Emit(element, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("SetBinding(global::System.Windows.Controls.Primitives.UniformGrid.RowsProperty,");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"RowCount\")");
    }
}
