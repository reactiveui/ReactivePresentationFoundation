// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Data;
using System.Windows.Documents;
using System.Xml.Linq;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the native hyperlink navigation target dependency property contract.</summary>
public sealed class HyperlinkTargetNameParityTests
{
    /// <summary>The style target value.</summary>
    private const string StyledTarget = "styled";

    /// <summary>The presentation markup namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>Verifies reflected designer and nullable metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectedContractMatchesNative()
    {
        var property = typeof(Hyperlink).GetProperty(nameof(Hyperlink.TargetName))!;
        var attributes = string.Join("|", GetAttributeStrings(property));
        await Assert.That(attributes).IsEqualTo("[System.ComponentModel.BindableAttribute((Boolean)True)]|"
            + "[System.Windows.CustomCategoryAttribute(\"Navigation\")]|"
            + "[System.Windows.LocalizabilityAttribute((System.Windows.LocalizationCategory)0, Modifiability = 0)]");
        await Assert.That(new NullabilityInfoContext().Create(property).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(new NullabilityInfoContext().Create(property).WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property.GetMethod!.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(property.SetMethod!.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(property.GetMethod.ReturnParameter.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(property.SetMethod.GetParameters()[0].GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(HasNullableAttributes(typeof(Hyperlink))).IsFalse();
        var field = typeof(Hyperlink).GetField(nameof(Hyperlink.TargetNameProperty))!;
        await Assert.That(field.IsStatic && field.IsInitOnly && field.IsPublic).IsTrue();
        var propertyId = Hyperlink.TargetNameProperty;
        await Assert.That(propertyId.OwnerType).IsEqualTo(typeof(Hyperlink));
        await Assert.That(propertyId.PropertyType).IsEqualTo(typeof(string));
        var metadata = (FrameworkPropertyMetadata)propertyId.GetMetadata(typeof(Hyperlink));
        await Assert.That(metadata.DefaultValue).IsEqualTo(string.Empty);
        await Assert.That(metadata.Inherits || metadata.AffectsMeasure || metadata.AffectsRender).IsFalse();
        await Assert.That(propertyId.ValidateValueCallback is null).IsTrue();
    }

    /// <summary>Verifies arbitrary target strings and null retain their local values.</summary>
    /// <param name="target">The target name.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("_blank")]
    [Arguments("")]
    [Arguments(null)]
    [Arguments("has spaces")]
    [Arguments("a\nb")]
    public async Task LocalValueRoundTrips(string? target)
    {
        var hyperlink = new Hyperlink();
        await Assert.That(hyperlink.ReadLocalValue(Hyperlink.TargetNameProperty)).IsEqualTo(DependencyProperty.UnsetValue);
        hyperlink.TargetName = target!;
        await Assert.That(hyperlink.TargetName).IsEqualTo(target);
        await Assert.That(hyperlink.ReadLocalValue(Hyperlink.TargetNameProperty)).IsEqualTo(target);
        hyperlink.ClearValue(Hyperlink.TargetNameProperty);
        await Assert.That(hyperlink.TargetName).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies style, local and binding precedence use the same property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleAndBindingUseTargetProperty()
    {
        var hyperlink = new Hyperlink();
        var style = new Style(typeof(Hyperlink));
        style.Setters.Add(new Setter(Hyperlink.TargetNameProperty, StyledTarget));
        hyperlink.Style = style;
        await Assert.That(hyperlink.TargetName).IsEqualTo(StyledTarget);
        var source = new Hyperlink { TargetName = "bound" };
        _ = BindingOperations.SetBinding(hyperlink, Hyperlink.TargetNameProperty, new Binding(nameof(Hyperlink.TargetName)) { Source = source });
        await Assert.That(hyperlink.TargetName).IsEqualTo("bound");
        source.TargetName = "updated";
        await Assert.That(hyperlink.TargetName).IsEqualTo("updated");
        BindingOperations.ClearBinding(hyperlink, Hyperlink.TargetNameProperty);
        await Assert.That(hyperlink.TargetName).IsEqualTo(StyledTarget);
        var paragraph = new Paragraph(hyperlink);
        paragraph.SetValue(Hyperlink.TargetNameProperty, "parent");
        hyperlink.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(hyperlink.TargetName).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies document serialization retains effective nonempty target values.</summary>
    /// <param name="mode">The property value source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("unset")]
    [Arguments("empty")]
    [Arguments("null")]
    [Arguments("local")]
    [Arguments("style")]
    [Arguments("style-empty")]
    [Arguments("binding")]
    [Arguments("binding-empty")]
    public async Task SaveUsesEffectiveNonemptyTarget(string mode)
    {
        var hyperlink = new Hyperlink(new Run("text"));
        SetTargetSource(hyperlink, mode);
        var previousLocalValue = hyperlink.ReadLocalValue(Hyperlink.TargetNameProperty);
        var document = new FlowDocument(new Paragraph(hyperlink));
        await using var stream = new MemoryStream();
        new TextRange(document.ContentStart, document.ContentEnd).Save(stream, DataFormats.Xaml);
        stream.Position = 0;
        var xml = XDocument.Load(stream);
        XAttribute? target = null;
        foreach (var node in xml.Descendants(XName.Get(nameof(Hyperlink), PresentationNamespace)))
        {
            target = node.Attribute(nameof(Hyperlink.TargetName));
        }

        await Assert.That(target?.Value).IsEqualTo(mode switch
        {
            "local" or "style" or "binding" => StyledTarget,
            "empty" or "binding-empty" => string.Empty,
            _ => null,
        });
        await Assert.That(hyperlink.ReadLocalValue(Hyperlink.TargetNameProperty)).IsEqualTo(previousLocalValue);
    }

    /// <summary>Verifies an omitted target remains unset after loading markup.</summary>
    /// <param name="hasTarget">Whether markup supplies a target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LoadRetainsTargetLocalState(bool hasTarget)
    {
        var attribute = hasTarget ? " TargetName=\"frame\"" : string.Empty;
        var xml = $"<Section xmlns=\"{PresentationNamespace}\"><Paragraph><Hyperlink{attribute}><Run>text</Run></Hyperlink></Paragraph></Section>";
        var document = new FlowDocument();
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        new TextRange(document.ContentStart, document.ContentEnd).Load(stream, DataFormats.Xaml);
        var hyperlink = (Hyperlink)((Paragraph)document.Blocks.FirstBlock).Inlines.FirstInline;
        await Assert.That(hyperlink.TargetName).IsEqualTo(hasTarget ? "frame" : string.Empty);
        await Assert.That(ReferenceEquals(hyperlink.ReadLocalValue(Hyperlink.TargetNameProperty), DependencyProperty.UnsetValue)).IsEqualTo(!hasTarget);
    }

    /// <summary>Assigns the native serialization property value source.</summary>
    /// <param name="hyperlink">The hyperlink to configure.</param>
    /// <param name="mode">The property value source.</param>
    private static void SetTargetSource(Hyperlink hyperlink, string mode)
    {
        if (mode is "style" or "style-empty")
        {
            var style = new Style(typeof(Hyperlink));
            style.Setters.Add(new Setter(Hyperlink.TargetNameProperty, mode == "style-empty" ? string.Empty : StyledTarget));
            hyperlink.Style = style;
        }
        else if (mode is "binding" or "binding-empty")
        {
            _ = BindingOperations.SetBinding(hyperlink, Hyperlink.TargetNameProperty, new Binding { Source = mode == "binding-empty" ? string.Empty : StyledTarget });
        }
        else if (mode != "unset")
        {
            hyperlink.TargetName = mode switch { "empty" => string.Empty, "null" => null!, _ => StyledTarget };
        }
    }

    /// <summary>Reads raw custom attribute representations.</summary>
    /// <param name="member">The reflected member.</param>
    /// <returns>The raw attributes.</returns>
    private static IEnumerable<string> GetAttributeStrings(MemberInfo member)
    {
        foreach (var attribute in member.GetCustomAttributesData())
        {
            yield return attribute.ToString();
        }
    }

    /// <summary>Detects compiler nullable attributes.</summary>
    /// <param name="member">The reflected member.</param>
    /// <returns>Whether nullable context was emitted.</returns>
    private static bool HasNullableAttributes(MemberInfo member)
    {
        foreach (var attribute in member.GetCustomAttributesData())
        {
            if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
            {
                return true;
            }
        }

        return false;
    }
}
