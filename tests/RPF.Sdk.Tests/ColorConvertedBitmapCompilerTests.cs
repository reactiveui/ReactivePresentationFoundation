// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Checks compiled color-converted image markup and its page URI context.</summary>
public sealed class ColorConvertedBitmapCompilerTests
{
    /// <summary>The diagnostic and logical path for image brush fixtures.</summary>
    private const string BrushPage = "Brush.xaml";

    /// <summary>The linked brush page path.</summary>
    private const string LinkedBrushPage = "Views/Brush.xaml";

    /// <summary>The brush fixture assembly name.</summary>
    private const string BrushAssembly = "Sample";

    /// <summary>The emitted color bitmap with the common image and profile fixture.</summary>
    private const string CommonColorBitmap = "ColorConvertedBitmapExtension(\"image.bmp source.icc\")";

    /// <summary>The template assignment for an image source.</summary>
    private const string TemplateImageSource = ".SetTemplateValue(global::System.Windows.Controls.Image.SourceProperty";

    /// <summary>The local assignment for an image source.</summary>
    private const string LocalImageSource = ".Source =";

    /// <summary>The visual lookup for the shared profile-argument fixture.</summary>
    private const string ProfileArgumentLookup = ".FindResource(\"ProfileArguments\")";

    /// <summary>The component URI for the linked brush page.</summary>
    private const string BrushComponentUri = "/Sample;component/Views/Brush.xaml";

    /// <summary>The emitted image-brush construction.</summary>
    private const string ImageBrushConstruction = "new global::System.Windows.Media.ImageBrush()";

    /// <summary>The emitted bitmap construction.</summary>
    private const string BitmapImageConstruction = "new global::System.Windows.Media.Imaging.BitmapImage()";

    /// <summary>The keyed brush opening markup.</summary>
    private const string ResourceBrushOpening = "<Grid.Resources><ImageBrush x:Key='Brush'>";

    /// <summary>The inline brush opening markup.</summary>
    private const string InlineBrushOpening = "<Border.Background><ImageBrush>";

    /// <summary>The keyed brush closing markup.</summary>
    private const string ResourceBrushClosing = "</ImageBrush></Grid.Resources>";

    /// <summary>The inline brush closing markup.</summary>
    private const string InlineBrushClosing = "</ImageBrush></Border.Background>";

    /// <summary>The inline brush host name.</summary>
    private const string BorderHostName = "Border";

    /// <summary>The bitmap initialization start call.</summary>
    private const string BeginBitmapInit = ".BeginInit();";

    /// <summary>The bitmap initialization end call.</summary>
    private const string EndBitmapInit = ".EndInit();";

    /// <summary>Uses the logical page and component assembly for relative profile resources.</summary>
    /// <param name="template">Whether to emit a template value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImageSourceRetainsMarkupAndPageIdentity(bool template)
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{ColorConvertedBitmap ../image.bmp ../source.icc ../destination.icc}" />
            """);
        var emitter = new XamlEmitter(new("Physical.xaml"), "Linked Views/Page.xaml", false, true, "Sample.Assembly");
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains("/Sample.Assembly;component/Linked Views/Page.xaml");
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(\"../image.bmp ../source.icc ../destination.icc\")");
        await Assert.That(source).Contains("typeof(global::System.Windows.Markup.IUriContext)");
        await Assert.That(source).Contains(template ? TemplateImageSource : LocalImageSource);
    }

    /// <summary>Resolves the short and full extension names in the presentation namespace.</summary>
    /// <param name="name">The extension token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ColorConvertedBitmap")]
    [Arguments("ColorConvertedBitmapExtension")]
    [Arguments("p:ColorConvertedBitmap")]
    [Arguments("p:ColorConvertedBitmapExtension")]
    public async Task PresentationNamespaceAliasesCompile(string name)
    {
        string markup = $"{{{name} image.bmp source.icc}}";
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:p="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new("Alias.xaml"), "Alias.xaml");
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains(CommonColorBitmap);
    }

    /// <summary>Resolves the extension through its WPF CLR namespace and assembly.</summary>
    /// <param name="name">The extension token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("w:ColorConvertedBitmap")]
    [Arguments("w:ColorConvertedBitmapExtension")]
    public async Task PresentationFrameworkClrNamespaceCompiles(string name)
    {
        string markup = $"{{{name} image.bmp source.icc}}";
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:w="clr-namespace:System.Windows;assembly=PresentationFramework"
                   Source="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new("ClrAlias.xaml"), "ClrAlias.xaml");
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains(CommonColorBitmap);
    }

    /// <summary>Preserves the empty argument for the extension's normal missing-image diagnostic.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyMarkupUsesTheExtensionDiagnostic()
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Source="{ColorConvertedBitmap}" />
            """);
        var emitter = new XamlEmitter(new("Empty.xaml"), "Empty.xaml");
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"\")");
    }

    /// <summary>Quoted positional text reaches the extension without its markup delimiters.</summary>
    /// <param name="quote">The XML-safe markup quote.</param>
    /// <param name="template">Whether the value is assigned inside a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("'", false)]
    [Arguments("'", true)]
    [Arguments("&quot;", false)]
    [Arguments("&quot;", true)]
    public async Task QuotedImageArgumentsRetainTheirText(string quote, bool template)
    {
        var element = XamlDocument.Parse($"<Image xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Source=\"{{ColorConvertedBitmap {quote} image.bmp source.icc {quote}}}\" />");
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains("ColorConvertedBitmapExtension(\" image.bmp source.icc \")");
        await Assert.That(source).Contains(template ? TemplateImageSource : LocalImageSource);
    }

    /// <summary>Incomplete or multiple quoted arguments do not silently become image paths.</summary>
    /// <param name="argument">The invalid positional text.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("'image profile")]
    [Arguments("'image profile' extra")]
    public async Task InvalidQuotedImageArgumentsAreRejected(string argument)
    {
        var element = XamlDocument.Parse($"<Image xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Source=\"{{ColorConvertedBitmap {argument}}}\" />");
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Quoted brush markup decodes a markup escape before passing the argument to the extension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedBrushArgumentDecodesEscapes()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Preview" ImageSource="{ColorConvertedBitmap 'image\,one.bmp source.icc'}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"image,one.bmp source.icc\")");
    }

    /// <summary>Unquoted positional text decodes WPF markup escapes for images and image brushes.</summary>
    /// <param name="brush">Whether the target is a keyed image brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnquotedImageArgumentsDecodeEscapes(bool brush)
    {
        const string markup = "{ColorConvertedBitmap image\\,one.bmp source\\=profile.icc}";
        string content = brush
            ? $"<Grid.Resources><ImageBrush x:Key='Preview' ImageSource='{markup}' /></Grid.Resources>"
            : $"<Image Source='{markup}' />";
        var element = XamlDocument.Parse($"<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>{content}</Grid>");
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"image,one.bmp source=profile.icc\")");
    }

    /// <summary>An incomplete escape is rejected instead of becoming part of an image URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnquotedImageArgumentRejectsIncompleteEscape()
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Source="{ColorConvertedBitmap image.bmp source.icc\}" />
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>WPF treats unescaped commas and equals signs as markup delimiters.</summary>
    /// <param name="argument">The malformed positional text.</param>
    /// <param name="brush">Whether the target is a keyed brush.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("image,one.bmp source.icc", false)]
    [Arguments("image,one.bmp source.icc", true)]
    [Arguments("image=one.bmp source.icc", false)]
    [Arguments("image=one.bmp source.icc", true)]
    [Arguments("image\\,one.bmp source=profile.icc", false)]
    public async Task UnescapedImageArgumentDelimitersAreRejected(string argument, bool brush)
    {
        string markup = $"{{ColorConvertedBitmap {argument}}}";
        string content = brush
            ? $"<Grid.Resources><ImageBrush x:Key='Preview' ImageSource='{markup}' /></Grid.Resources>"
            : $"<Image Source='{markup}' />";
        var element = XamlDocument.Parse($"<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>{content}</Grid>");
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Unquoted argument boundary whitespace is trimmed before the extension receives its value.</summary>
    /// <param name="whitespace">The XML-encoded boundary whitespace.</param>
    /// <param name="template">Whether the value is assigned inside a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("&#x9;", false)]
    [Arguments("&#x9;", true)]
    [Arguments("&#xA;", false)]
    [Arguments("&#xD;", false)]
    public async Task UnquotedImageArgumentTrimsBoundaryWhitespace(string whitespace, bool template)
    {
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{ColorConvertedBitmap {{whitespace}}image.bmp source.icc{{whitespace}}}" />
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        await Assert.That(emitter.Statements.ToString()).Contains(CommonColorBitmap);
    }

    /// <summary>Nested static resource arguments are resolved in the image's lexical scope.</summary>
    /// <param name="template">Whether the image is produced by a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImageSourceSupportsNestedStaticResource(bool template)
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{ColorConvertedBitmap {StaticResource ProfileArguments}}" />
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage) { ResourceLookup = template ? "resources" : null };
        _ = emitter.Emit(element, null, template);
        string source = template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        string lookup = template ? "resources[\"ProfileArguments\"]" : ProfileArgumentLookup;
        await Assert.That(source).Contains(lookup);
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
        await Assert.That(source).Contains(template ? TemplateImageSource : LocalImageSource);
        if (template)
        {
            return;
        }

        await Assert.That(emitter.Statements.ToString()).DoesNotContain("FindResource(\"ProfileArguments\")");
    }

    /// <summary>Quoted text resembling resource markup remains a literal extension argument.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedNestedResourceTextRemainsLiteral()
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   Source="{ColorConvertedBitmap '{StaticResource ProfileArguments}'}" />
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"{StaticResource ProfileArguments}\")");
        await Assert.That(emitter.DeferredStatements.ToString()).DoesNotContain("FindResource");
    }

    /// <summary>The WPF CLR namespace form declares the string used by nested markup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClrStringResourceCanSupplyColorBitmapArguments()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:sys="clr-namespace:System;assembly=mscorlib">
                <Grid.Resources><sys:String x:Key="ProfileArguments">image.bmp source.icc</sys:String></Grid.Resources>
                <Image Source="{ColorConvertedBitmap {StaticResource ProfileArguments}}" />
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("\"image.bmp source.icc\"");
        await Assert.That(emitter.DeferredStatements.ToString()).Contains(ProfileArgumentLookup);
    }

    /// <summary>Brush resource arguments use the dictionary or attached visual appropriate to their scope.</summary>
    /// <param name="resource">Whether the brush is a keyed resource.</param>
    /// <param name="template">Whether an inline brush belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task ImageBrushSupportsNestedColorBitmapResource(bool resource, bool template)
    {
        string root = resource ? "Grid" : BorderHostName;
        const string imageSource = "ImageSource='{ColorConvertedBitmap {StaticResource ProfileArguments}}'";
        string content = resource
            ? $"<Grid.Resources><ImageBrush x:Key='Brush' {imageSource} /></Grid.Resources>"
            : $"<Border.Background><ImageBrush {imageSource} /></Border.Background>";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{content}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage) { ResourceLookup = template ? "scope" : null };
        _ = emitter.Emit(element, null, template);
        string source = resource || template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        string lookup = template ? "scope[\"ProfileArguments\"]" : ProfileArgumentLookup;
        if (resource)
        {
            lookup = "TryGetValue(\"ProfileArguments\"";
        }

        await Assert.That(source).Contains(lookup);
        await Assert.That(source).Contains("new global::System.Windows.ColorConvertedBitmapExtension(");
        await Assert.That(source).Contains(".ImageSource =");
    }

    /// <summary>Keyed brush arguments check the local dictionary before enclosing scopes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task KeyedBrushColorBitmapSearchesEnclosingResourceScopes()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><x:String x:Key="ProfileArguments">image.bmp source.icc</x:String></Grid.Resources>
                <Grid><Grid.Resources><ImageBrush x:Key="Brush"
                    ImageSource="{ColorConvertedBitmap {StaticResource ProfileArguments}}" /></Grid.Resources></Grid>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        int local = source.IndexOf(".TryGetValue(\"ProfileArguments\"", StringComparison.Ordinal);
        int parent = source.IndexOf(ProfileArgumentLookup, StringComparison.Ordinal);
        await Assert.That(local).IsGreaterThan(-1);
        await Assert.That(parent).IsGreaterThan(local);
    }

    /// <summary>Named and Type keys use the ordinary static-resource key resolver.</summary>
    /// <param name="key">The nested resource key markup.</param>
    /// <param name="brush">Whether the target is an inline image brush.</param>
    /// <param name="expected">The expected emitted key expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ResourceKey=ProfileArguments", false, "\"ProfileArguments\"")]
    [Arguments("ResourceKey=ProfileArguments", true, "\"ProfileArguments\"")]
    [Arguments("{x:Type Button}", false, "typeof(global::System.Windows.Controls.Button)")]
    [Arguments("{x:Type Button}", true, "typeof(global::System.Windows.Controls.Button)")]
    [Arguments("ResourceKey={x:Type Button}", false, "typeof(global::System.Windows.Controls.Button)")]
    public async Task NestedColorBitmapResourceSupportsNamedAndTypeKeys(string key, bool brush, string expected)
    {
        string markup = $"{{ColorConvertedBitmap {{StaticResource {key}}}}}";
        string content = brush ? $"<Border.Background><ImageBrush ImageSource='{markup}' /></Border.Background>" : string.Empty;
        string root = brush ? BorderHostName : "Image";
        string attribute = brush ? string.Empty : $"Source='{markup}'";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" {{attribute}}>{{content}}</{{root}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.DeferredStatements.ToString()).Contains($".FindResource({expected})");
    }

    /// <summary>A nested Static extension supplies the constructor argument directly.</summary>
    /// <param name="extension">The nested static-member markup.</param>
    /// <param name="brush">Whether the target is an inline image brush.</param>
    /// <param name="template">Whether the target belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("x:Static local:Values.Argument", false, false)]
    [Arguments("x:Static Member=local:Values.Argument", false, true)]
    [Arguments("lang:StaticExtension local:Values.Argument", true, false)]
    [Arguments("x:Static local:Values.Argument", true, true)]
    public async Task ColorBitmapSupportsNestedStaticMember(string extension, bool brush, bool template)
    {
        string markup = $"{{ColorConvertedBitmap {{{extension}}}}}";
        string content = brush ? $"<Border.Background><ImageBrush ImageSource='{markup}' /></Border.Background>" : string.Empty;
        string root = brush ? BorderHostName : "Image";
        string attribute = brush ? string.Empty : $"Source='{markup}'";
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                      xmlns:lang="http://schemas.microsoft.com/winfx/2006/xaml"
                      xmlns:local="clr-namespace:Fixtures" {{attribute}}>{{content}}</{{root}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(global::Fixtures.Values.Argument)");
        await Assert.That(emitter.DeferredStatements.ToString()).DoesNotContain("global::Fixtures.Values.Argument");
    }

    /// <summary>Quoted Static-looking content stays a literal rather than being evaluated.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedStaticColorBitmapArgumentStaysLiteral()
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:local="clr-namespace:Fixtures"
                   Source="{ColorConvertedBitmap '{x:Static local:Values.Argument}'}" />
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("ColorConvertedBitmapExtension(\"{x:Static local:Values.Argument}\")");
    }

    /// <summary>Emits a keyed image brush with a converted image and opacity.</summary>
    /// <param name="name">The extension token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ColorConvertedBitmap")]
    [Arguments("p:ColorConvertedBitmapExtension")]
    public async Task ImageBrushResourceUsesConvertedSource(string name)
    {
        string markup = $"{{{name} image.bmp source.icc}}";
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                  xmlns:p="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Grid.Resources>
                    <ImageBrush x:Key="Preview" ImageSource="{{markup}}" Opacity="0.5" />
                </Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(ImageBrushConstruction);
        await Assert.That(source).Contains(".ImageSource = (global::System.Windows.Media.ImageSource)new global::System.Windows.ColorConvertedBitmapExtension");
        await Assert.That(source).Contains(".Opacity = 0.5d;");
        await Assert.That(source).Contains(BrushComponentUri);
        await Assert.That(source).Contains("[\"Preview\"] =");
    }

    /// <summary>Resolves ordinary image brush URIs using the compiled page identity.</summary>
    /// <param name="uri">The source URI.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("../Assets/image.bmp")]
    [Arguments("Assets/image%20one.bmp")]
    [Arguments("/Assets/image.bmp")]
    [Arguments("https://example.test/image.bmp")]
    public async Task ImageBrushResourceResolvesUri(string uri)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Preview" ImageSource="{{uri}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains("BitmapFrame.Create(new global::System.Uri(");
        await Assert.That(source).Contains(BrushComponentUri);
        await Assert.That(source).Contains($"\"{uri}\")");
    }

    /// <summary>Compiles static or dynamic resources for an Image.Source.</summary>
    /// <param name="dynamicResource">Whether to use a dynamic resource.</param>
    /// <param name="template">Whether the image belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task ImageSourceCompilesResource(bool dynamicResource, bool template)
    {
        string markup = dynamicResource ? "{DynamicResource Picture}" : "{StaticResource Picture}";
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Source="{{markup}}" />
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString() + emitter.DeferredStatements;
        string dynamicExpected = template
            ? "SetTemplateResourceReference(global::System.Windows.Controls.Image.SourceProperty"
            : "SetResourceReference(global::System.Windows.Controls.Image.SourceProperty";
        string expected = dynamicResource ? dynamicExpected : "(global::System.Windows.Media.ImageSource)";
        await Assert.That(source).Contains(expected);
        await Assert.That(source).Contains("\"Picture\"");
    }

    /// <summary>Compiles a bitmap in an Image.Source property element.</summary>
    /// <param name="template">Whether the image belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ImageSourceCompilesNestedBitmap(bool template)
    {
        var element = XamlDocument.Parse("""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Image.Source><BitmapImage UriSource="image.bmp" DecodePixelWidth="80" /></Image.Source>
            </Image>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(BitmapImageConstruction);
        await Assert.That(source).Contains(".DecodePixelWidth = 80;");
        await Assert.That(source).Contains(BrushComponentUri);
        await Assert.That(source).Contains(template
            ? ".SetTemplateValue(global::System.Windows.Controls.Image.SourceProperty,"
            : ".Source = ");
    }

    /// <summary>Rejects conflicting or malformed nested bitmap sources.</summary>
    /// <param name="attribute">The Image attribute.</param>
    /// <param name="content">The Image.Source content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Source='first.bmp'", "<BitmapImage UriSource='second.bmp' />")]
    [Arguments("Image.Source='{ColorConvertedBitmap first.bmp source.icc}'", "<BitmapImage UriSource='second.bmp' />")]
    [Arguments("", "<BitmapImage x:Key='Wrong' UriSource='image.bmp' />")]
    [Arguments("", "text<BitmapImage UriSource='image.bmp' />")]
    [Arguments("", "<BitmapImage UriSource='a.bmp' /><BitmapImage UriSource='b.bmp' />")]
    public async Task ImageSourceRejectsMalformedNestedBitmap(string attribute, string content)
    {
        var element = XamlDocument.Parse($$"""
            <Image xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                   xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" {{attribute}}>
                <Image.Source>{{content}}</Image.Source>
            </Image>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Compiles a bitmap resource shared by an image brush.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImageBrushResourceUsesSharedBitmap()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources>
                    <BitmapImage x:Key="Picture" UriSource="../image.bmp" />
                    <ImageBrush x:Key="Preview" ImageSource="{StaticResource Picture}" />
                </Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(BitmapImageConstruction);
        await Assert.That(source).Contains(BeginBitmapInit);
        await Assert.That(source).Contains(EndBitmapInit);
        await Assert.That(source).Contains("global::System.Windows.Markup.IUriContext");
        await Assert.That(source).Contains(BrushComponentUri);
        await Assert.That(source).Contains("new global::System.Uri(\"../image.bmp\", global::System.UriKind.RelativeOrAbsolute)");
        await Assert.That(source).Contains(".ImageSource = (global::System.Windows.Media.ImageSource)");
        await Assert.That(source).Contains("TryGetValue(\"Picture\"");
    }

    /// <summary>Rejects unsupported bitmap resource initialization forms.</summary>
    /// <param name="content">The bitmap attributes or content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("")]
    [Arguments("UriSource='{Binding Image}'")]
    [Arguments("UriSource='image.bmp' DecodePixelWidth='{Binding Width}'")]
    [Arguments("UriSource='image.bmp' DecodePixelHeight='not-a-number'")]
    public async Task BitmapResourceRejectsUnsupportedForms(string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" {{content}} /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Compiles decode dimensions during bitmap initialization.</summary>
    /// <param name="property">The decode size property.</param>
    /// <param name="value">The integer literal.</param>
    /// <param name="expected">The normalized emitted integer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("DecodePixelWidth", "80", "80")]
    [Arguments("DecodePixelHeight", " +45 ", "45")]
    [Arguments("DecodePixelWidth", "-1", "-1")]
    public async Task BitmapResourceCompilesDecodeDimensions(string property, string value, string expected)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" {{property}}="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        int assignment = source.IndexOf($".{property} = {expected};", StringComparison.Ordinal);
        await Assert.That(assignment).IsGreaterThan(source.IndexOf(BeginBitmapInit, StringComparison.Ordinal));
        await Assert.That(assignment).IsLessThan(source.IndexOf(EndBitmapInit, StringComparison.Ordinal));
    }

    /// <summary>Compiles bitmap cache and creation option literals.</summary>
    /// <param name="property">The bitmap option property.</param>
    /// <param name="value">The source value.</param>
    /// <param name="expected">A generated option expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("CacheOption", "OnDemand", "BitmapCacheOption.OnDemand")]
    [Arguments("CacheOption", "1", "BitmapCacheOption.OnLoad")]
    [Arguments("CreateOptions", "PreservePixelFormat", "BitmapCreateOptions.PreservePixelFormat")]
    [Arguments("CreateOptions", "DelayCreation, IgnoreImageCache", "BitmapCreateOptions.DelayCreation | global::System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreImageCache")]
    [Arguments("CreateOptions", "5", "(global::System.Windows.Media.Imaging.BitmapCreateOptions)5")]
    public async Task BitmapResourceCompilesOptions(string property, string value, string expected)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" {{property}}="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        int assignment = source.IndexOf(expected, StringComparison.Ordinal);
        await Assert.That(assignment).IsGreaterThan(source.IndexOf(BeginBitmapInit, StringComparison.Ordinal));
        await Assert.That(assignment).IsLessThan(source.IndexOf(EndBitmapInit, StringComparison.Ordinal));
    }

    /// <summary>Rejects invalid bitmap option literals.</summary>
    /// <param name="property">The bitmap option property.</param>
    /// <param name="value">The invalid value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("CacheOption", "Unknown")]
    [Arguments("CreateOptions", "DelayCreation, Unknown")]
    [Arguments("CreateOptions", "{Binding Options}")]
    public async Task BitmapResourceRejectsOptions(string property, string value)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" {{property}}="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Compiles a literal bitmap crop rectangle.</summary>
    /// <param name="value">The source rectangle literal.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("80,45,160,90")]
    [Arguments("Empty")]
    public async Task BitmapResourceCompilesSourceRectangle(string value)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" SourceRect="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        int assignment = source.IndexOf($".SourceRect = global::System.Windows.Int32Rect.Parse(\"{value}\");", StringComparison.Ordinal);
        await Assert.That(assignment).IsGreaterThan(source.IndexOf(BeginBitmapInit, StringComparison.Ordinal));
        await Assert.That(assignment).IsLessThan(source.IndexOf(EndBitmapInit, StringComparison.Ordinal));
    }

    /// <summary>Rejects dynamic crop rectangles in the compiled resource subset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BitmapResourceRejectsDynamicSourceRectangle()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" SourceRect="{Binding Crop}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Compiles supported rotation names and numeric values.</summary>
    /// <param name="value">The source literal.</param>
    /// <param name="expected">The expected enum member.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Rotate0", "Rotate0")]
    [Arguments("rotate90", "Rotate90")]
    [Arguments("2", "Rotate180")]
    [Arguments("Rotate270", "Rotate270")]
    public async Task BitmapResourceCompilesRotation(string value, string expected)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" Rotation="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        int assignment = source.IndexOf($".Rotation = global::System.Windows.Media.Imaging.Rotation.{expected};", StringComparison.Ordinal);
        await Assert.That(assignment).IsGreaterThan(source.IndexOf(BeginBitmapInit, StringComparison.Ordinal));
        await Assert.That(assignment).IsLessThan(source.IndexOf(EndBitmapInit, StringComparison.Ordinal));
    }

    /// <summary>Rejects invalid rotation values during compilation.</summary>
    /// <param name="value">The invalid literal.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("4")]
    [Arguments("Rotate45")]
    [Arguments("{Binding Angle}")]
    public async Task BitmapResourceRejectsRotation(string value)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><BitmapImage x:Key="Picture" UriSource="image.bmp" Rotation="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Constructs image-brush binding validation rules before installing the binding.</summary>
    /// <param name="resource">Whether the brush is a keyed resource.</param>
    /// <param name="template">Whether the inline owner belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task ImageBrushBindingObjectCompilesValidationRules(bool resource, bool template)
    {
        string opening = resource ? ResourceBrushOpening : InlineBrushOpening;
        string closing = resource ? ResourceBrushClosing : InlineBrushClosing;
        string root = resource ? "Grid" : BorderHostName;
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}<ImageBrush.ImageSource><Binding Path="Picture"><Binding.ValidationRules>
                    <ExceptionValidationRule /><DataErrorValidationRule />
                </Binding.ValidationRules></Binding></ImageBrush.ImageSource>{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        string source = resource || template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        int first = source.IndexOf("ValidationRules.Add(", StringComparison.Ordinal);
        int second = source.IndexOf("ValidationRules.Add(", first + 1, StringComparison.Ordinal);
        int attach = source.IndexOf("BindingOperations.SetBinding(", StringComparison.Ordinal);
        await Assert.That(source).Contains("new global::System.Windows.Controls.ExceptionValidationRule()");
        await Assert.That(source).Contains("new global::System.Windows.Controls.DataErrorValidationRule()");
        await Assert.That(first).IsGreaterThan(-1);
        await Assert.That(second).IsGreaterThan(first);
        await Assert.That(attach).IsGreaterThan(second);
    }

    /// <summary>Defers inline binding-object converter lookup until the visual is attached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlineImageBrushBindingObjectDefersConverterLookup()
    {
        var element = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background>
                    <ImageBrush><ImageBrush.ImageSource><Binding Path="Picture" Converter="{StaticResource ImageConverter}" /></ImageBrush.ImageSource></ImageBrush>
                </Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        string immediate = emitter.Statements.ToString();
        string deferred = emitter.DeferredStatements.ToString();
        await Assert.That(immediate).DoesNotContain("FindResource(\"ImageConverter\")");
        await Assert.That(deferred).Contains("FindResource(\"ImageConverter\")");
        await AssertImageBrushBinding(deferred);
    }

    /// <summary>Compiles a nested binding object on an image brush.</summary>
    /// <param name="resource">Whether the brush is a keyed resource.</param>
    /// <param name="template">Whether the inline owner belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task ImageBrushCompilesBindingObject(bool resource, bool template)
    {
        string opening = resource ? ResourceBrushOpening : InlineBrushOpening;
        string closing = resource ? ResourceBrushClosing : InlineBrushClosing;
        string root = resource ? "Grid" : BorderHostName;
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}<ImageBrush.ImageSource><Binding Path="Picture" /></ImageBrush.ImageSource>{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        string source = resource || template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        await AssertImageBrushBinding(source);
    }

    /// <summary>Compiles a binding on a keyed brush image source.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImageBrushResourceCompilesBinding()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Brush" ImageSource="{Binding Picture}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        string source = emitter.Statements.ToString();
        await AssertImageBrushBinding(source);
        await Assert.That(source).Contains("[\"Brush\"] =");
    }

    /// <summary>Compiles a binding on an inline brush image source.</summary>
    /// <param name="template">Whether the owner belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InlineImageBrushCompilesBinding(bool template)
    {
        var element = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="{Binding Picture}" /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        string source = template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        await AssertImageBrushBinding(source);
    }

    /// <summary>Resolves inline brush sources from the owning visual's resources.</summary>
    /// <param name="template">Whether the owner belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InlineImageBrushResolvesStaticImage(bool template)
    {
        var element = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background><ImageBrush ImageSource="{StaticResource Picture}" /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, template);
        string source = template ? emitter.Statements.ToString() : emitter.DeferredStatements.ToString();
        await Assert.That(source).Contains(".ImageSource = (global::System.Windows.Media.ImageSource)");
        await Assert.That(source).Contains(".FindResource(\"Picture\")");
    }

    /// <summary>Compiles a bitmap nested in an image-brush property element.</summary>
    /// <param name="resource">Whether the brush is a keyed resource.</param>
    /// <param name="template">Whether the parent belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, false)]
    [Arguments(false, true)]
    public async Task ImageBrushCompilesNestedBitmap(bool resource, bool template)
    {
        string opening = resource ? ResourceBrushOpening : InlineBrushOpening;
        string closing = resource ? ResourceBrushClosing : InlineBrushClosing;
        string root = resource ? "Grid" : BorderHostName;
        var element = XamlDocument.Parse($$"""
            <{{root}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                {{opening}}<ImageBrush.ImageSource><BitmapImage UriSource="image.bmp" DecodePixelWidth="80" /></ImageBrush.ImageSource>{{closing}}
            </{{root}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(ImageBrushConstruction);
        await Assert.That(source).Contains(BitmapImageConstruction);
        await Assert.That(source).Contains(".DecodePixelWidth = 80;");
        await Assert.That(source).Contains(".ImageSource = ");
        await Assert.That(source).Contains(BrushComponentUri);
    }

    /// <summary>Rejects malformed nested bitmap source declarations.</summary>
    /// <param name="attribute">The image brush attribute.</param>
    /// <param name="content">The property-element content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("ImageSource='image.bmp'", "<ImageBrush.ImageSource><BitmapImage UriSource='other.bmp' /></ImageBrush.ImageSource>")]
    [Arguments("", "<ImageBrush.ImageSource><BitmapImage UriSource='a.bmp' /><BitmapImage UriSource='b.bmp' /></ImageBrush.ImageSource>")]
    [Arguments("", "<ImageBrush.ImageSource><BitmapImage x:Key='Wrong' UriSource='a.bmp' /></ImageBrush.ImageSource>")]
    [Arguments("", "<ImageBrush.ImageSource><Image /></ImageBrush.ImageSource>")]
    public async Task ImageBrushRejectsMalformedNestedSource(string attribute, string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Brush" {{attribute}}>{{content}}</ImageBrush></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Assigns an inline image brush with the appropriate template precedence.</summary>
    /// <param name="property">The border brush property.</param>
    /// <param name="template">Whether the border belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Background", false)]
    [Arguments("Background", true)]
    [Arguments("BorderBrush", false)]
    [Arguments("BorderBrush", true)]
    public async Task InlineBorderImageBrushUsesPropertyPrecedence(string property, bool template)
    {
        var element = XamlDocument.Parse($$"""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.{{property}}>
                    <ImageBrush ImageSource="{ColorConvertedBitmap image.bmp source.icc}" TileMode="Tile" />
                </Border.{{property}}>
            </Border>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(ImageBrushConstruction);
        await Assert.That(source).Contains(".ImageSource = (global::System.Windows.Media.ImageSource)new global::System.Windows.ColorConvertedBitmapExtension");
        await Assert.That(source).Contains(".TileMode = global::System.Windows.Media.TileMode.Tile;");
        await Assert.That(source).Contains(template
            ? $".SetTemplateValue(global::System.Windows.Controls.Border.{property}Property,"
            : $".{property} =");
    }

    /// <summary>Does not silently discard text surrounding an inline brush.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlineBorderBrushRejectsTextContent()
    {
        var element = XamlDocument.Parse("""
            <Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <Border.Background>unexpected<ImageBrush /></Border.Background>
            </Border>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("An inline brush property cannot contain text.");
    }

    /// <summary>Assigns inline brushes to supported panels and controls.</summary>
    /// <param name="owner">The property owner.</param>
    /// <param name="property">The brush property.</param>
    /// <param name="template">Whether to use template value storage.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Grid", "Background", false)]
    [Arguments("Grid", "Background", true)]
    [Arguments("TextBlock", "Background", false)]
    [Arguments("TextBlock", "Background", true)]
    [Arguments("StackPanel", "Background", false)]
    [Arguments("StackPanel", "Background", true)]
    [Arguments("Canvas", "Background", false)]
    [Arguments("Canvas", "Background", true)]
    [Arguments("DockPanel", "Background", false)]
    [Arguments("DockPanel", "Background", true)]
    [Arguments("WrapPanel", "Background", false)]
    [Arguments("WrapPanel", "Background", true)]
    [Arguments("UniformGrid", "Background", false)]
    [Arguments("UniformGrid", "Background", true)]
    [Arguments("Button", "Background", false)]
    [Arguments("Button", "Background", true)]
    [Arguments("Button", "BorderBrush", false)]
    [Arguments("Button", "BorderBrush", true)]
    [Arguments("CheckBox", "Background", false)]
    [Arguments("CheckBox", "Background", true)]
    [Arguments("CheckBox", "BorderBrush", false)]
    [Arguments("CheckBox", "BorderBrush", true)]
    [Arguments("TextBox", "Background", false)]
    [Arguments("TextBox", "BorderBrush", true)]
    [Arguments("ComboBox", "Background", false)]
    [Arguments("ComboBox", "BorderBrush", true)]
    [Arguments("Slider", "Background", false)]
    [Arguments("Slider", "BorderBrush", true)]
    [Arguments("ProgressBar", "Background", false)]
    [Arguments("ProgressBar", "BorderBrush", true)]
    [Arguments("Label", "Background", false)]
    [Arguments("Label", "BorderBrush", true)]
    public async Task InlinePanelAndControlBrushUsesPropertyPrecedence(string owner, string property, bool template)
    {
        var element = XamlDocument.Parse($$"""
            <{{owner}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <{{owner}}.{{property}}>
                    <ImageBrush ImageSource="{ColorConvertedBitmap image.bmp source.icc}" />
                </{{owner}}.{{property}}>
            </{{owner}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(ImageBrushConstruction);
        string ownerType = owner == "UniformGrid" ? "global::System.Windows.Controls.Primitives.UniformGrid" : $"global::System.Windows.Controls.{owner}";
        await Assert.That(source).Contains(template
            ? $".SetTemplateValue({ownerType}.{property}Property,"
            : $".{property} =");
    }

    /// <summary>Compiles image brushes as text and control foregrounds.</summary>
    /// <param name="owner">The qualified property owner.</param>
    /// <param name="template">Whether to use template value storage.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("TextBlock", false)]
    [Arguments("TextBlock", true)]
    [Arguments("Button", false)]
    [Arguments("Button", true)]
    [Arguments("CheckBox", false)]
    [Arguments("CheckBox", true)]
    [Arguments("TextBox", false)]
    [Arguments("TextBox", true)]
    [Arguments("ComboBox", false)]
    [Arguments("ComboBox", true)]
    [Arguments("Slider", false)]
    [Arguments("Slider", true)]
    [Arguments("ProgressBar", false)]
    [Arguments("ProgressBar", true)]
    [Arguments("Label", false)]
    [Arguments("Label", true)]
    public Task InlineForegroundUsesPropertyPrecedence(string owner, bool template) =>
        InlinePanelAndControlBrushUsesPropertyPrecedence(owner, "Foreground", template);

    /// <summary>Compiles a base-class brush property on a supported derived element.</summary>
    /// <param name="elementName">The derived element type.</param>
    /// <param name="owner">The declared property owner.</param>
    /// <param name="property">The brush property.</param>
    /// <param name="template">Whether the element belongs to a template.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Grid", "Panel", "Background", false)]
    [Arguments("Grid", "Panel", "Background", true)]
    [Arguments("StackPanel", "Panel", "Background", false)]
    [Arguments("StackPanel", "Panel", "Background", true)]
    [Arguments("Canvas", "Panel", "Background", false)]
    [Arguments("Canvas", "Panel", "Background", true)]
    [Arguments("DockPanel", "Panel", "Background", false)]
    [Arguments("DockPanel", "Panel", "Background", true)]
    [Arguments("WrapPanel", "Panel", "Background", false)]
    [Arguments("WrapPanel", "Panel", "Background", true)]
    [Arguments("UniformGrid", "Panel", "Background", false)]
    [Arguments("UniformGrid", "Panel", "Background", true)]
    [Arguments("Button", "Control", "Background", false)]
    [Arguments("Button", "Control", "Background", true)]
    [Arguments("Button", "Control", "BorderBrush", false)]
    [Arguments("Button", "Control", "BorderBrush", true)]
    [Arguments("CheckBox", "Control", "Background", false)]
    [Arguments("CheckBox", "Control", "Background", true)]
    [Arguments("CheckBox", "Control", "BorderBrush", false)]
    [Arguments("CheckBox", "Control", "BorderBrush", true)]
    [Arguments("TextBox", "Control", "Background", false)]
    [Arguments("TextBox", "Control", "Background", true)]
    [Arguments("ComboBox", "Control", "Background", false)]
    [Arguments("ComboBox", "Control", "Background", true)]
    [Arguments("Slider", "Control", "BorderBrush", false)]
    [Arguments("Slider", "Control", "BorderBrush", true)]
    [Arguments("ProgressBar", "Control", "Background", false)]
    [Arguments("ProgressBar", "Control", "Background", true)]
    [Arguments("Label", "Control", "BorderBrush", false)]
    [Arguments("Label", "Control", "BorderBrush", true)]
    [Arguments("Button", "Control", "Foreground", false)]
    [Arguments("Button", "Control", "Foreground", true)]
    [Arguments("CheckBox", "Control", "Foreground", false)]
    [Arguments("CheckBox", "Control", "Foreground", true)]
    public async Task InlineBaseOwnerBrushUsesPropertyPrecedence(string elementName, string owner, string property, bool template)
    {
        var element = XamlDocument.Parse($$"""
            <{{elementName}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <{{owner}}.{{property}}><ImageBrush ImageSource="image.bmp" /></{{owner}}.{{property}}>
            </{{elementName}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), LinkedBrushPage, false, true, BrushAssembly);
        _ = emitter.Emit(element, null, template);
        string source = emitter.Statements.ToString();
        await Assert.That(source).Contains(ImageBrushConstruction);
        await Assert.That(source).Contains(template
            ? $".SetTemplateValue(global::System.Windows.Controls.{owner}.{property}Property,"
            : $".{property} =");
    }

    /// <summary>Rejects a base property declared on an unrelated element.</summary>
    /// <param name="elementName">The unrelated element type.</param>
    /// <param name="owner">The declared property owner.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Button", "Panel")]
    [Arguments("Grid", "Control")]
    public async Task InlineBaseOwnerRejectsUnrelatedElement(string elementName, string owner)
    {
        var element = XamlDocument.Parse($$"""
            <{{elementName}} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
                <{{owner}}.Background><ImageBrush ImageSource="image.bmp" /></{{owner}}.Background>
            </{{elementName}}>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
    }

    /// <summary>Emits the supported tile layout properties with their typed values.</summary>
    /// <param name="property">The brush property name.</param>
    /// <param name="value">The XAML literal.</param>
    /// <param name="expression">The expected generated value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Stretch", "uniformtofill", "global::System.Windows.Media.Stretch.UniformToFill")]
    [Arguments("TileMode", "4", "global::System.Windows.Media.TileMode.Tile")]
    [Arguments("ViewportUnits", "RelativeToBoundingBox", "global::System.Windows.Media.BrushMappingMode.RelativeToBoundingBox")]
    [Arguments("ViewboxUnits", "0", "global::System.Windows.Media.BrushMappingMode.Absolute")]
    [Arguments("AlignmentX", "Right", "global::System.Windows.Media.AlignmentX.Right")]
    [Arguments("AlignmentY", "bottom", "global::System.Windows.Media.AlignmentY.Bottom")]
    [Arguments("Viewport", "0,0,0.5,0.5", "global::System.Windows.Rect.Parse(\"0,0,0.5,0.5\")")]
    [Arguments("Viewbox", "Empty", "global::System.Windows.Rect.Parse(\"Empty\")")]
    public async Task ImageBrushResourceCompilesLayout(string property, string value, string expression)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Preview" {{property}}="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        _ = emitter.Emit(element, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains($".{property} = {expression};");
    }

    /// <summary>Rejects undefined or nonliteral tile layout values.</summary>
    /// <param name="property">The brush property name.</param>
    /// <param name="value">The unsupported literal.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("TileMode", "Unknown")]
    [Arguments("Stretch", "4")]
    [Arguments("ViewportUnits", "2")]
    [Arguments("AlignmentX", "{Binding Side}")]
    public async Task ImageBrushResourceRejectsInvalidLayout(string property, string value)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Preview" {{property}}="{{value}}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("Brush.xaml(");
    }

    /// <summary>Rejects image brush sources outside the implemented resource subset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImageBrushUnsupportedSourceHasDiagnostic()
    {
        var element = XamlDocument.Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Preview" ImageSource="{Unknown Picture}" /></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("ImageBrush.ImageSource requires an image URI or ColorConvertedBitmap markup.");
    }

    /// <summary>Rejects child content instead of silently discarding it.</summary>
    /// <param name="content">The unsupported brush child content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("unexpected")]
    [Arguments("<ImageBrush.ImageSource />")]
    public async Task ImageBrushChildContentHasDiagnostic(string content)
    {
        var element = XamlDocument.Parse($$"""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                  xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
                <Grid.Resources><ImageBrush x:Key="Preview">{{content}}</ImageBrush></Grid.Resources>
            </Grid>
            """);
        var emitter = new XamlEmitter(new(BrushPage), BrushPage);
        var error = await Assert.That(() => emitter.Emit(element, null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(error);
        await Assert.That(error.Message).Contains("ImageBrush does not support child content.");
    }

    /// <summary>Reports unsupported targets and malformed syntax at the source location.</summary>
    /// <param name="markup">The source XAML.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("<TextBlock xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Text='{ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{ColorConvertedBitmap image profile' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{missing:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:p='urn:other' Source='{p:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:w='clr-namespace:System.Windows;assembly=Other' Source='{w:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:w='clr-namespace:X;assembly=PresentationFramework' Source='{w:ColorConvertedBitmap image profile}' />")]
    [Arguments("<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Source='{ColorConvertedBitmap}}' />")]
    public async Task UnsupportedMarkupHasSourceDiagnostic(string markup)
    {
        var emitter = new XamlEmitter(new("Invalid.xaml"), "Invalid.xaml");
        var exception = await Assert.That(() => emitter.Emit(XamlDocument.Parse(markup), null, false)).Throws<InvalidDataException>();
        ArgumentNullException.ThrowIfNull(exception);
        await Assert.That(exception.Message).Contains("Invalid.xaml(");
    }

    /// <summary>Checks the emitted image brush binding target and path.</summary>
    /// <param name="source">The generated source.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertImageBrushBinding(string source)
    {
        await Assert.That(source).Contains("global::System.Windows.Data.BindingOperations.SetBinding(");
        await Assert.That(source).Contains("global::System.Windows.Media.ImageBrush.ImageSourceProperty");
        await Assert.That(source).Contains("new global::System.Windows.Data.Binding(\"Picture\")");
    }
}
