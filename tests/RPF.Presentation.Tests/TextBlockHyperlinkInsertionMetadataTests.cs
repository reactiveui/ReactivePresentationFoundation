// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks the audited WPF constructor metadata and hyperlink native XAML content.</summary>
[NotInParallel]
public sealed class TextBlockHyperlinkInsertionMetadataTests
{
    /// <summary>The framework XAML namespace declaration.</summary>
    private const string NamespaceDeclaration = "xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The parsed content text.</summary>
    private const string ContentText = "link text";

    /// <summary>Child overload parameters match the actual .NET 10 WPF reference assembly.</summary>
    /// <param name="withPosition">Whether to inspect the positioned two-argument overload.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildOverloadsRetainExactNullableObliviousMetadata(bool withPosition)
    {
        Type[] signature = withPosition ? [typeof(Inline), typeof(TextPointer)] : [typeof(Inline)];
        var constructor = typeof(Hyperlink).GetConstructor(signature);
        await Assert.That(constructor).IsNotNull();
        await Assert.That(constructor!.IsPublic).IsTrue();
        await Assert.That(constructor.IsStatic).IsFalse();
        await Assert.That(constructor.DeclaringType).IsEqualTo(typeof(Hyperlink));
        var parameters = constructor.GetParameters();
        await Assert.That(parameters.Length).IsEqualTo(signature.Length);
        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            await Assert.That(parameter.ParameterType).IsEqualTo(signature[index]);
            await Assert.That(parameter.Name).IsEqualTo(index == 0 ? "childInline" : "insertionPosition");
            await Assert.That(parameter.Position).IsEqualTo(index);
            await Assert.That(parameter.Attributes).IsEqualTo(ParameterAttributes.None);
            await Assert.That(parameter.IsOptional).IsFalse();
            await Assert.That(parameter.HasDefaultValue).IsFalse();
            var nullability = new NullabilityInfoContext().Create(parameter);
            await Assert.That(nullability.ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(nullability.WriteState).IsEqualTo(NullabilityState.Unknown);
        }

        await Assert.That(typeof(Hyperlink).GetConstructor([typeof(TextPointer)])).IsNull();
    }

    /// <summary>The inherited read-only content contract has an exact known factory and independent collections.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SchemaCreatesExactHyperlinkAndReadsInheritedOwnedContent()
    {
        var type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(Hyperlink));
        var content = type.ContentProperty;
        var first = (Hyperlink)type.Invoker.CreateInstance([]);
        var second = (Hyperlink)type.Invoker.CreateInstance([]);
        var property = typeof(Hyperlink).GetProperty(nameof(Span.Inlines))!;
        var attribute = typeof(Hyperlink).GetCustomAttribute<ContentPropertyAttribute>(true);
        await Assert.That(type.IsUnknown).IsFalse();
        await Assert.That(type.UnderlyingType).IsEqualTo(typeof(Hyperlink));
        await Assert.That(first.GetType()).IsEqualTo(typeof(Hyperlink));
        await Assert.That(second.GetType()).IsEqualTo(typeof(Hyperlink));
        await Assert.That(first).IsNotSameReferenceAs(second);
        await Assert.That(first.Inlines).IsNotSameReferenceAs(second.Inlines);
        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.Name).IsEqualTo(nameof(Span.Inlines));
        await Assert.That(typeof(Hyperlink).GetCustomAttribute<ContentPropertyAttribute>(false)).IsNull();
        await Assert.That(property.DeclaringType).IsEqualTo(typeof(Span));
        await Assert.That(property.SetMethod).IsNull();
        await Assert.That(property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()!.Visibility)
            .IsEqualTo(DesignerSerializationVisibility.Content);
        await Assert.That(content.Name).IsEqualTo(nameof(Span.Inlines));
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(typeof(InlineCollection));
        await Assert.That(content.Type.IsCollection).IsTrue();
        await Assert.That(content.IsUnknown).IsFalse();
        await Assert.That(content.IsReadOnly).IsTrue();
        await Assert.That(content.IsReadPublic).IsTrue();
        await Assert.That(content.IsWritePublic).IsFalse();
        var view = (InlineCollection)content.Invoker.GetValue(first);
        await Assert.That(view).IsNotSameReferenceAs(first.Inlines);
        await Assert.That(type.GetMember(nameof(Span.Inlines)).Invoker.GetValue(first)).IsNotSameReferenceAs(first.Inlines);
        var child = new Run(ContentText);
        first.Inlines.Add(child);
        await Assert.That(view.FirstInline).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(first);
        await Assert.That(second.Inlines.Count).IsEqualTo(0);
    }

    /// <summary>Public parsing uses the hyperlink factory and inherited implicit or explicit inline content.</summary>
    /// <param name="explicitContent">Whether to spell out the collection property.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PublicParserRetainsExactRootAndRunOwnership(bool explicitContent)
    {
        const string Body = $"<Run>{ContentText}</Run>";
        string content = explicitContent ? $"<Hyperlink.Inlines>{Body}</Hyperlink.Inlines>" : Body;
        object parsed = WpfXamlReader.Parse($"<Hyperlink {NamespaceDeclaration}>{content}</Hyperlink>");
        await Assert.That(parsed).IsTypeOf<Hyperlink>();
        var link = (Hyperlink)parsed;
        await Assert.That(link.Parent).IsNull();
        await Assert.That(link.Inlines.Count).IsEqualTo(1);
        await Assert.That(link.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)link.Inlines[0];
        await Assert.That(run.Parent).IsSameReferenceAs(link);
        await Assert.That(run.Text).IsEqualTo(ContentText);
    }
}
