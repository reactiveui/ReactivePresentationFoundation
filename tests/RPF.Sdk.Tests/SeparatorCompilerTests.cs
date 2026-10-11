// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Verifies separator construction and explicit templates in application markup.</summary>
public sealed class SeparatorCompilerTests
{
    /// <summary>Accepts a separator with an explicit control template in the presentation namespace.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SeparatorAcceptsAnExplicitTemplate()
    {
        var element = XamlDocument.Parse("""
            <Separator xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Height="8">
              <Separator.Template><ControlTemplate><Border Height="2" Background="Gray" /></ControlTemplate></Separator.Template>
            </Separator>
            """);
        var emitter = new XamlEmitter(new("Separator.xaml"));
        _ = emitter.Emit(element, null, false);
        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("new global::System.Windows.Controls.Separator()");
        await Assert.That(generated).Contains(".Template =");
    }
}
