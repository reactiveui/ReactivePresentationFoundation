// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks color-converted bitmap markup on object-valued content.</summary>
public sealed class ColorBitmapContentCompilerTests
{
    /// <summary>Compiles converted bitmap content on supported framework owners and template instances.</summary>
    /// <param name="owner">The XAML content control type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Window")]
    [Arguments("ContentControl")]
    [Arguments("ContentPresenter")]
    [Arguments("UserControl")]
    [Arguments("Label")]
    [Arguments("CheckBox")]
    [Arguments("RadioButton")]
    [Arguments("HeaderedContentControl")]
    [Arguments("GroupBox")]
    [Arguments("Expander")]
    [Arguments("ScrollViewer")]
    [Arguments("ListBoxItem")]
    [Arguments("ComboBoxItem")]
    [Arguments("TabItem")]
    [Arguments("ToolTip")]
    [Arguments("RepeatButton")]
    public async Task FrameworkContentOwnersAcceptColorConvertedBitmap(string owner)
    {
        foreach (bool template in new[] { false, true })
        {
            var element = XamlDocument.Parse($"<{owner} xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Content='{{ColorConvertedBitmap image.bmp source.icc}}' />");
            var emitter = new XamlEmitter(new("Content.xaml"), "Content.xaml");
            _ = emitter.Emit(element, null, template);
            string source = emitter.Statements.ToString();
            string type = owner switch
            {
                "Window" => "global::System.Windows.Window",
                "RepeatButton" => "global::System.Windows.Controls.Primitives.RepeatButton",
                _ => $"global::System.Windows.Controls.{owner}",
            };
            await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
            await Assert.That(source).Contains(template ? $".SetTemplateValue({type}.ContentProperty" : ".Content =");
        }
    }

    /// <summary>Compiles the converted image as object-valued button content.</summary>
    /// <param name="template">Whether the button belongs to a template.</param>
    /// <param name="argument">The extension argument.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "image.bmp source.icc")]
    [Arguments(true, "image.bmp source.icc")]
    [Arguments(false, "{StaticResource ProfileArguments}")]
    [Arguments(true, "{StaticResource ProfileArguments}")]
    [Arguments(false, "{x:Static local:Values.Argument}")]
    [Arguments(true, "{x:Static local:Values.Argument}")]
    public async Task ButtonContentAcceptsColorConvertedBitmap(bool template, string argument)
    {
        var element = XamlDocument.Parse($$"""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:local="clr-namespace:Fixtures" Content="{ColorConvertedBitmap {{argument}}}" />
            """);
        var emitter = new XamlEmitter(new("Brush.xaml"), "Views/Brush.xaml", false, true, "Sample");
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString() + emitter.DeferredStatements;
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
        await Assert.That(source).Contains("/Sample;component/Views/Brush.xaml");
        await Assert.That(source).Contains(template ? ".SetTemplateValue(global::System.Windows.Controls.Button.ContentProperty" : ".Content =");
        if (!argument.StartsWith("{StaticResource", StringComparison.Ordinal))
        {
            return;
        }

        await Assert.That(source).Contains(".FindResource(\"ProfileArguments\")");
    }
}
