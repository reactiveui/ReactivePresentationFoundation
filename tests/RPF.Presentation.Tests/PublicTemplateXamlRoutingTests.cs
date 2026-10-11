// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Exercises implicit template content through the public XML reader and real instance owners.</summary>
[NotInParallel]
public sealed class PublicTemplateXamlRoutingTests
{
    /// <summary>The presentation and XAML namespace declarations used by template inputs.</summary>
    private const string NamespaceDeclarations = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

    /// <summary>The root name repeated across independent template instances.</summary>
    private const string RootName = "templateRoot";

    /// <summary>The child name expressed with the ordinary CLR Name property.</summary>
    private const string ChildName = "namedChild";

    /// <summary>The available measure dimension used to construct data presentation.</summary>
    private const double AvailableSize = 100;

    /// <summary>Implicit children use deferred content and give each control a fresh tree and name scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplicitControlTemplateCreatesFreshNamedRoots()
    {
        var template = ParseControlTemplate("{x:Type Button}");
        await AssertDeferredShape(template);
        await Assert.That(template.TargetType).IsEqualTo(typeof(Button));
        var first = new Button { Template = template };
        var second = new Button { Template = template };
        await Assert.That(first.ApplyTemplate()).IsTrue();
        await Assert.That(second.ApplyTemplate()).IsTrue();
        var firstRoot = (Grid)template.FindName(RootName, first);
        var secondRoot = (Grid)template.FindName(RootName, second);
        await Assert.That(firstRoot).IsNotSameReferenceAs(secondRoot);
        await Assert.That(firstRoot.TemplatedParent).IsSameReferenceAs(first);
        await Assert.That(secondRoot.TemplatedParent).IsSameReferenceAs(second);
        await Assert.That(template.FindName(ChildName, first)).IsSameReferenceAs(firstRoot.Children[0]);
        await Assert.That(template.FindName(ChildName, second)).IsSameReferenceAs(secondRoot.Children[0]);
        await Assert.That(((INameScope)template).FindName(RootName)).IsNull();
    }

    /// <summary>The lexical target type follows the public reader's framework type conversion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LexicalControlTemplateTargetTypeResolvesButton()
    {
        var template = ParseControlTemplate(nameof(Button));
        await Assert.That(template.TargetType).IsEqualTo(typeof(Button));
        await AssertDeferredShape(template);
        await Assert.That(new Button { Template = template }.ApplyTemplate()).IsTrue();
    }

    /// <summary>Explicit Template content retains its existing real deferred-loading behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitTemplateMemberRemainsDeferred()
    {
        var template = (ControlTemplate)WpfXamlReader.Parse(
            $"<ControlTemplate {NamespaceDeclarations}><ControlTemplate.Template><Border x:Name='{RootName}'/></ControlTemplate.Template></ControlTemplate>");
        await AssertDeferredShape(template);
        await Assert.That(template.LoadContent()).IsNotSameReferenceAs(template.LoadContent());
    }

    /// <summary>Explicit VisualTree continues to accept a factory tree without setting deferred-content flags.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitVisualTreeRemainsFactoryContent()
    {
        var template = (ControlTemplate)WpfXamlReader.Parse(
            $"<ControlTemplate {NamespaceDeclarations}><ControlTemplate.VisualTree>" +
            $"<FrameworkElementFactory Type='{{x:Type Border}}' Name='{RootName}'/>" +
            "</ControlTemplate.VisualTree></ControlTemplate>");
        await Assert.That(template.HasContent).IsFalse();
        await Assert.That(template.Template).IsNull();
        await Assert.That(template.VisualTree).IsNotNull();
        await Assert.That(template.ShouldSerializeVisualTree()).IsTrue();
        template.Seal();
        await Assert.That(template.LoadContent()).IsNotSameReferenceAs(template.LoadContent());
    }

    /// <summary>Implicit data content constructs independent roots with each presenter's item context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplicitDataTemplateUsesFreshItemContexts()
    {
        var template = (DataTemplate)WpfXamlReader.Parse($"<DataTemplate {NamespaceDeclarations}><Border x:Name='{RootName}'/></DataTemplate>");
        await AssertDeferredShape(template);
        var firstItem = new object();
        var secondItem = new object();
        var first = new ContentPresenter { Content = firstItem, ContentTemplate = template };
        var second = new ContentPresenter { Content = secondItem, ContentTemplate = template };
        first.Measure(new(AvailableSize, AvailableSize));
        second.Measure(new(AvailableSize, AvailableSize));
        var firstRoot = (Border)template.FindName(RootName, first);
        var secondRoot = (Border)template.FindName(RootName, second);
        await Assert.That(firstRoot).IsNotSameReferenceAs(secondRoot);
        await Assert.That(firstRoot.DataContext).IsSameReferenceAs(firstItem);
        await Assert.That(secondRoot.DataContext).IsSameReferenceAs(secondItem);
    }

    /// <summary>Deferred replay retains aliases declared on the enclosing object after the reader has closed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeferredReplayRetainsOuterNamespaceAlias()
    {
        var host = (Button)WpfXamlReader.Parse(
            $"<Button {NamespaceDeclarations} xmlns:outer='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
            "<Button.Template><ControlTemplate TargetType='{x:Type outer:Button}'>" +
            $"<Border x:Name='{RootName}' Tag='{{x:Type outer:Button}}'/>" +
            "</ControlTemplate></Button.Template></Button>");
        await Assert.That(host.ApplyTemplate()).IsTrue();
        var root = (Border)host.Template!.FindName(RootName, host);
        await Assert.That(root.Tag).IsEqualTo(typeof(Button));
        var fresh = (Border)host.Template.LoadContent();
        await Assert.That(fresh.Tag).IsEqualTo(typeof(Button));
        await Assert.That(fresh).IsNotSameReferenceAs(root);
    }

    /// <summary>Parses the implicit control definition with the requested target-type syntax.</summary>
    /// <param name="targetType">The lexical or markup-extension type expression.</param>
    /// <returns>The parsed template after the public reader closes its writer.</returns>
    private static ControlTemplate ParseControlTemplate(string targetType) =>
        (ControlTemplate)WpfXamlReader.Parse($"<ControlTemplate {NamespaceDeclarations} TargetType='{targetType}'><Grid x:Name='{RootName}'><Border Name='{ChildName}'/></Grid></ControlTemplate>");

    /// <summary>Checks the canonical observable distinction between deferred and factory definitions.</summary>
    /// <param name="template">The parsed framework template.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertDeferredShape(FrameworkTemplate template)
    {
        await Assert.That(template.HasContent).IsTrue();
        await Assert.That(template.Template).IsNotNull();
        await Assert.That(template.VisualTree).IsNull();
        await Assert.That(template.ShouldSerializeVisualTree()).IsTrue();
    }
}
