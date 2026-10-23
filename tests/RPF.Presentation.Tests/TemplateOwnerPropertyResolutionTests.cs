// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;
using PublicReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks property ownership through real public template markup and deferred names.</summary>
[NotInParallel]
public sealed class TemplateOwnerPropertyResolutionTests
{
    /// <summary>The resolved value shared by trigger setter cases.</summary>
    private const string ResolvedValue = "resolved";

    /// <summary>The declared part name shared by name-resolution cases.</summary>
    private const string PartName = "part";

    /// <summary>The deliberately undeclared target name.</summary>
    private const string MissingName = "missing";

    /// <summary>The duplicate name used by deferred assignment cases.</summary>
    private const string DuplicateName = "same";

    /// <summary>The outer name declared by the public nested-template case.</summary>
    private const string OuterName = "outerName";

    /// <summary>The boundary name declared by the nested name-scope case.</summary>
    private const string ScopeName = "scope";

    /// <summary>The child name hidden by the nested name-scope boundary.</summary>
    private const string InnerName = "inner";

    /// <summary>The resource name excluded from the outer template scope.</summary>
    private const string ResourceName = "resourceName";

    /// <summary>The nested template name excluded from the outer template scope.</summary>
    private const string NestedName = "nestedName";

    /// <summary>The style name excluded from the outer template scope.</summary>
    private const string StyleName = "styleName";

    /// <summary>The namespace declarations shared by public markup cases.</summary>
    private const string Namespaces = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";

    /// <summary>The explicit button template target declaration.</summary>
    private const string ButtonTarget = "TargetType='{x:Type Button}'";

    /// <summary>The unnamed minimal template subtree.</summary>
    private const string BorderTree = "<Border/>";

    /// <summary>An unnamed setter uses the declared ControlTemplate target.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterUsesExplicitControlTemplateOwner()
    {
        var template = ReadControl(ButtonTarget, BorderTree, "Content", null);
        await Assert.That(GetSetter(template).Property).IsSameReferenceAs(ContentControl.ContentProperty);
        await Assert.That(GetSetter(template).Value).IsEqualTo(ResolvedValue);
    }

    /// <summary>The default Control owner supplies properties when TargetType is absent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SetterUsesDefaultControlOwner()
    {
        var template = ReadControl(string.Empty, BorderTree, "HorizontalContentAlignment", null, "Center");
        await Assert.That(GetSetter(template).Property).IsSameReferenceAs(Control.HorizontalContentAlignmentProperty);
        await Assert.That(GetSetter(template).Value).IsEqualTo(HorizontalAlignment.Center);
    }

    /// <summary>A named child resolves a property unavailable on the template owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedSetterUsesXamlNameDeclaredType()
    {
        var template = ReadControl(ButtonTarget, $"<TextBlock x:Name='{PartName}'/>", "Text", PartName);
        await Assert.That(GetSetter(template).Property).IsSameReferenceAs(TextBlock.TextProperty);
    }

    /// <summary>The runtime name alias participates in the same declared type map.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedSetterUsesRuntimeNameAlias()
    {
        var template = ReadControl(ButtonTarget, $"<TextBlock Name='{PartName}'/>", "Text", PartName);
        await Assert.That(GetSetter(template).Property).IsSameReferenceAs(TextBlock.TextProperty);
    }

    /// <summary>An explicit qualified owner takes precedence over a missing target name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QualifiedPropertyWinsOverNamedTarget()
    {
        var template = ReadControl(string.Empty, BorderTree, "TextBlock.Text", MissingName);
        await Assert.That(GetSetter(template).Property).IsSameReferenceAs(TextBlock.TextProperty);
    }

    /// <summary>Data templates resolve owner properties against ContentPresenter rather than DataType.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataTemplateUsesContentPresenterOwner()
    {
        var template = (DataTemplate)PublicReader.Parse(
            $"<DataTemplate {Namespaces} DataType='{{x:Type TextBlock}}'><Border/>" +
            $"<DataTemplate.Triggers><Trigger><Trigger.Setters><Setter Property='Content' Value='{ResolvedValue}'/>" +
            "</Trigger.Setters></Trigger></DataTemplate.Triggers></DataTemplate>");
        var setter = (Setter)((Trigger)template.Triggers[0]).Setters[0];
        await Assert.That(setter.Property).IsSameReferenceAs(ContentControl.ContentProperty);
        await Assert.That(EffectiveTarget(template)).IsEqualTo(typeof(ContentPresenter));
    }

    /// <summary>A nested template ceiling prevents the enclosing style target from supplying a property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OuterStyleTargetDoesNotLeakIntoTemplate()
    {
        var failure = await Assert.That(static () => PublicReader.Parse(
            $"<Style {Namespaces} TargetType='{{x:Type TextBlock}}'><Setter Property='Tag'><Setter.Value>" +
            "<ControlTemplate><Border/><ControlTemplate.Triggers><Trigger><Trigger.Setters>" +
            $"<Setter Property='Text' Value='{ResolvedValue}'/></Trigger.Setters></Trigger>" +
            "</ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>"))
            .Throws<System.Windows.Markup.XamlParseException>();
        await Assert.That(failure).IsNotNull();
    }

    /// <summary>A missing declared name retains dictionary lookup failure rather than owner fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingNamedTargetFails()
    {
        var failure = await Assert.That(static () => ReadControl(string.Empty, BorderTree, "Width", MissingName))
            .Throws<System.Windows.Markup.XamlParseException>();
        await Assert.That(FindCause<KeyNotFoundException>(failure!)).IsNotNull();
    }

    /// <summary>Duplicate declared names fail during assignment before content is published.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateNamesRejectTemplatePublication()
    {
        var content = Capture(true);
        ControlTemplate template = new();
        var failure = await Assert.That(() => template.Template = content).Throws<ArgumentException>();
        await Assert.That(failure).IsNotNull();
        await Assert.That(template.Template).IsNull();
        await Assert.That(template.HasContent).IsFalse();
        template.Template = Capture(false);
        await Assert.That(template.HasContent).IsTrue();
    }

    /// <summary>Resource dictionaries and nested templates and styles hide descendant names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDefinitionAndResourceNamesAreExcluded()
    {
        var template = (ControlTemplate)PublicReader.Parse(
            $"<ControlTemplate {Namespaces}><Grid><Grid.Resources>" +
            $"<ResourceDictionary><TextBlock x:Key='resource' x:Name='{ResourceName}'/>" +
            $"<ControlTemplate x:Key='nested'><TextBlock x:Name='{NestedName}'/></ControlTemplate>" +
            "<Style x:Key='style' TargetType='{x:Type Button}'><Setter Property='Tag'><Setter.Value>" +
            $"<TextBlock x:Name='{StyleName}'/></Setter.Value></Setter></Style>" +
            $"</ResourceDictionary></Grid.Resources><TextBlock x:Name='{OuterName}'/></Grid></ControlTemplate>");
        await Assert.That(GetNamedType(template, OuterName).UnderlyingType).IsEqualTo(typeof(TextBlock));
        await AssertMissingName(template, ResourceName);
        await AssertMissingName(template, NestedName);
        await AssertMissingName(template, StyleName);
    }

    /// <summary>A real name-scope owner is included while its child name belongs to the inner scope.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedNameScopeExcludesDescendants()
    {
        var template = new ControlTemplate { Template = CaptureNameScope() };
        await Assert.That(GetNamedType(template, ScopeName).UnderlyingType).IsEqualTo(typeof(ScopeBoundary));
        await AssertMissingName(template, InnerName);
    }

    /// <summary>Parsing metadata consumes fresh readers and leaves every deferred replay intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NameParsingPreservesFreshDeferredLoads()
    {
        var template = ReadControl(string.Empty, $"<TextBlock x:Name='{PartName}' Text='original'/>", "Text", PartName);
        var first = (TextBlock)template.LoadContent();
        var second = (TextBlock)template.LoadContent();
        await Assert.That(first).IsNotSameReferenceAs(second);
        await Assert.That(first.Name).IsEqualTo(PartName);
        first.Text = "changed";
        await Assert.That(second.Text).IsEqualTo("original");
        await Assert.That(GetSetter(template).Property).IsSameReferenceAs(TextBlock.TextProperty);
    }

    /// <summary>Parses a control template containing a genuine trigger setter destination.</summary>
    /// <param name="attributes">The template attributes.</param>
    /// <param name="content">The deferred child markup.</param>
    /// <param name="property">The setter property text.</param>
    /// <param name="name">The optional target name.</param>
    /// <param name="value">The setter value text.</param>
    /// <returns>The parsed definition.</returns>
    private static ControlTemplate ReadControl(string attributes, string content, string property, string? name, string value = ResolvedValue)
    {
        var target = name is null ? string.Empty : $"TargetName='{name}'";
        return (ControlTemplate)PublicReader.Parse(
            $"<ControlTemplate {Namespaces} {attributes}>{content}<ControlTemplate.Triggers><Trigger>" +
            $"<Trigger.Setters><Setter Property='{property}' {target} Value='{value}'/></Trigger.Setters>" +
            "</Trigger></ControlTemplate.Triggers></ControlTemplate>");
    }

    /// <summary>Gets the setter from a parsed control template.</summary>
    /// <param name="template">The parsed definition.</param>
    /// <returns>The first setter.</returns>
    private static Setter GetSetter(ControlTemplate template) => (Setter)((Trigger)template.Triggers[0]).Setters[0];

    /// <summary>Captures real deferred nodes without assigning a template owner.</summary>
    /// <param name="duplicate">Whether to repeat a declared name.</param>
    /// <returns>The retained content.</returns>
    private static TemplateContent Capture(bool duplicate)
    {
        XamlSchemaContext schema = new();
        var hostType = schema.GetXamlType(typeof(DeferredHost));
        var gridType = schema.GetXamlType(typeof(Grid));
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(hostType);
        writer.WriteStartMember(hostType.GetMember(nameof(DeferredHost.Content)));
        writer.WriteStartObject(gridType);
        writer.WriteStartMember(gridType.GetMember(nameof(Grid.Children)));
        writer.WriteGetObject();
        writer.WriteStartMember(XamlLanguage.Items);
        WriteNamedChild(writer, schema.GetXamlType(typeof(Border)), DuplicateName, XamlLanguage.Name);
        if (duplicate)
        {
            var child = schema.GetXamlType(typeof(TextBlock));
            WriteNamedChild(writer, child, DuplicateName, child.GetMember(nameof(TextBlock.Name)));
        }

        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.Close();
        return ((DeferredHost)writer.Result).Content!;
    }

    /// <summary>Captures a genuine nested name-scope type and its child.</summary>
    /// <returns>The deferred content.</returns>
    private static TemplateContent CaptureNameScope()
    {
        XamlSchemaContext schema = new();
        var hostType = schema.GetXamlType(typeof(DeferredHost));
        var scopeType = schema.GetXamlType(typeof(ScopeBoundary));
        using var writer = new XamlObjectWriter(schema);
        writer.WriteStartObject(hostType);
        writer.WriteStartMember(hostType.GetMember(nameof(DeferredHost.Content)));
        writer.WriteStartObject(scopeType);
        writer.WriteStartMember(XamlLanguage.Name);
        writer.WriteValue(ScopeName);
        writer.WriteEndMember();
        writer.WriteStartMember(scopeType.GetMember(nameof(Border.Child)));
        WriteNamedChild(writer, schema.GetXamlType(typeof(TextBlock)), InnerName, XamlLanguage.Name);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.Close();
        return ((DeferredHost)writer.Result).Content!;
    }

    /// <summary>Writes one named deferred framework element.</summary>
    /// <param name="writer">The enclosing object writer.</param>
    /// <param name="type">The declared element type.</param>
    /// <param name="name">The declared name.</param>
    /// <param name="member">The directive or runtime-name member.</param>
    private static void WriteNamedChild(XamlObjectWriter writer, XamlType type, string name, XamlMember member)
    {
        writer.WriteStartObject(type);
        writer.WriteStartMember(member);
        writer.WriteValue(name);
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Reads the internal declared-name query without widening the public surface.</summary>
    /// <param name="template">The definition to query.</param>
    /// <param name="name">The declared name.</param>
    /// <returns>The declared XAML type.</returns>
    private static XamlType GetNamedType(FrameworkTemplate template, string name) =>
        (XamlType)typeof(TemplateContent).GetMethod("GetTypeForName", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(template.Template, [name])!;

    /// <summary>Reads the effective target type from the framework definition.</summary>
    /// <param name="template">The definition to query.</param>
    /// <returns>The effective target type.</returns>
    private static Type EffectiveTarget(FrameworkTemplate template) =>
        (Type)typeof(FrameworkTemplate).GetProperty("TargetTypeInternal", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(template)!;

    /// <summary>Checks the dictionary failure for an excluded name.</summary>
    /// <param name="template">The template to query.</param>
    /// <param name="name">The excluded name.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertMissingName(FrameworkTemplate template, string name)
    {
        var failure = await Assert.That(() => GetNamedType(template, name)).Throws<TargetInvocationException>();
        await Assert.That(failure!.InnerException).IsTypeOf<KeyNotFoundException>();
    }

    /// <summary>Finds the original failure through parser wrappers.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="failure">The outer failure.</param>
    /// <returns>The matching exception, when present.</returns>
    private static T? FindCause<T>(Exception failure)
        where T : Exception
    {
        for (Exception? current = failure; current is not null; current = current.InnerException)
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }

    /// <summary>Owns a genuine nested name scope for the deferred-node boundary case.</summary>
    public sealed class ScopeBoundary : Border, INameScope
    {
        /// <summary>The independent names registered during instance replay.</summary>
        private readonly NameScope _scope = new();

        /// <inheritdoc/>
        object? INameScope.FindName(string name) => _scope.FindName(name);

        /// <inheritdoc/>
        void INameScope.RegisterName(string name, object scopedElement) => _scope.RegisterName(name, scopedElement);

        /// <inheritdoc/>
        void INameScope.UnregisterName(string name) => _scope.UnregisterName(name);
    }

    /// <summary>Supplies a real deferred content member for direct assignment failure checks.</summary>
    public sealed class DeferredHost : FrameworkElement
    {
        /// <summary>Gets or sets captured deferred content.</summary>
        public TemplateContent? Content { get; set; }
    }
}
