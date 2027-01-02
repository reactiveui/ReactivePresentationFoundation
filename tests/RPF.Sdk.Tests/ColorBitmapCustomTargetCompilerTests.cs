// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Sdk.Tests;

/// <summary>Checks semantic validation of custom converted-image targets.</summary>
public sealed class ColorBitmapCustomTargetCompilerTests
{
    /// <summary>The independent framework and application declarations.</summary>
    private const string Model = """
        #nullable enable
        namespace System.Windows
        {
            public class DependencyObject { }
            public class FrameworkElement : DependencyObject { }
            public class DependencyProperty { }
        }
        namespace System.Windows.Media { public class ImageSource { } }
        namespace System.Windows.Media.Imaging
        {
            public class BitmapSource : System.Windows.Media.ImageSource { }
            public class ColorConvertedBitmap : BitmapSource { }
        }
        namespace Fixture
        {
            public class ImageHost : System.Windows.FrameworkElement
            {
                public static readonly System.Windows.DependencyProperty PictureProperty = new();
                public static readonly System.Windows.DependencyProperty ConvertedProperty = new();
                public System.Windows.Media.ImageSource? Picture { get; set; }
                public System.Windows.Media.Imaging.BitmapSource? Bitmap { get; set; }
                public System.Windows.Media.Imaging.ColorConvertedBitmap? Converted { get; set; }
                public object Value { get; set; }
                public string Text { get; set; }
                public object Restricted { get; private set; }
                public static object StaticValue { get; set; }
            }
            public class Plain { public object Value { get; set; } }
        }
        """;

    /// <summary>Emits accessible custom image and object properties.</summary>
    /// <param name="property">The property name.</param>
    /// <param name="template">Whether to use a template value.</param>
    /// <param name="expected">The expected assignment.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Picture", false, ".@Picture =")]
    [Arguments("Value", false, ".@Value =")]
    [Arguments("Picture", true, ".SetTemplateValue(global::Fixture.ImageHost.@PictureProperty")]
    [Arguments("Bitmap", false, "(global::System.Windows.Media.Imaging.BitmapSource)")]
    [Arguments("Converted", false, ".SetValue(global::Fixture.ImageHost.@ConvertedProperty")]
    [Arguments("Converted", true, ".SetTemplateValue(global::Fixture.ImageHost.@ConvertedProperty")]
    public async Task CustomImageTargetCompiles(string property, bool template, string expected)
    {
        var emitter = Emitter();
        _ = emitter.Emit(Parse("ImageHost", property), null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(expected);
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
        if (property != "Converted")
        {
            return;
        }

        // The property system reports an unsuitable image. A cast would fail first with a different exception than WPF.
        await Assert.That(source).DoesNotContain("(global::System.Windows.Media.Imaging.ColorConvertedBitmap)");
    }

    /// <summary>Rejects unsafe or unproven custom properties.</summary>
    /// <param name="owner">The custom owner.</param>
    /// <param name="property">The target property.</param>
    /// <param name="template">Whether to use template storage.</param>
    /// <returns>The diagnostic assertion.</returns>
    [Test]
    [Arguments("ImageHost", "Text", false)]
    [Arguments("ImageHost", "Restricted", false)]
    [Arguments("ImageHost", "StaticValue", false)]
    [Arguments("ImageHost", "Missing", false)]
    [Arguments("ImageHost", "Value", true)]
    [Arguments("Plain", "Value", false)]
    public async Task InvalidCustomTargetIsRejected(string owner, string property, bool template)
    {
        var emitter = Emitter();
        await Assert.That(() => emitter.Emit(Parse(owner, property), null, template)).Throws<InvalidDataException>();
    }

    /// <summary>Creates an element with converted bitmap markup.</summary>
    /// <param name="owner">The custom element name.</param>
    /// <param name="property">The target property name.</param>
    /// <returns>The XAML element.</returns>
    private static XamlElement Parse(string owner, string property) => XamlDocument.Parse($$"""
        <f:{{owner}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:f="clr-namespace:Fixture"
                     {{property}}="{ColorConvertedBitmap image.bmp source.icc}" />
        """);

    /// <summary>Creates an emitter backed by independently declared compile-time symbols.</summary>
    /// <returns>The semantic emitter.</returns>
    private static XamlEmitter Emitter()
    {
        var compilation = CSharpCompilation.Create(
            "Fixture",
            [CSharpSyntaxTree.ParseText(Model)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new(OutputKind.DynamicallyLinkedLibrary));
        return new(new XamlSyntax("Fixture.xaml", new CompiledBindingSemantics(compilation)), "Fixture.xaml");
    }
}
