// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Verifies observable public content-member metadata and collection access.</summary>
[NotInParallel]
public sealed class TextBlockNativeContentSchemaTests
{
    /// <summary>The text projected into a lazily requested inline collection.</summary>
    private const string InitialText = "materialized text";

    /// <summary>The number of inlines created for a nonempty plain-text value.</summary>
    private const int SingleInlineCount = 1;

    /// <summary>Matches the content attribute declared by the pinned WPF Run source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RunDeclaresTextContentAndSchemaTargetsItsWritableTextProperty()
    {
        ContentPropertyAttribute? attribute = typeof(Run).GetCustomAttribute<ContentPropertyAttribute>(false);
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(Run));
        XamlMember content = type.ContentProperty;
        Run target = new();

        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.Name).IsEqualTo(nameof(Run.Text));
        await Assert.That(type.IsUnknown).IsFalse();
        await Assert.That(content.Name).IsEqualTo(nameof(Run.Text));
        await Assert.That(content.DeclaringType.UnderlyingType).IsEqualTo(typeof(Run));
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(content.IsUnknown).IsFalse();
        await Assert.That(content.IsReadOnly).IsFalse();
        await Assert.That(content.IsReadPublic).IsTrue();
        await Assert.That(content.IsWritePublic).IsTrue();
        await Assert.That(type.ContentProperty).IsSameReferenceAs(content);
        content.Invoker.SetValue(target, InitialText);
        await Assert.That(target.Text).IsEqualTo(InitialText);
        await Assert.That(content.Invoker.GetValue(target)).IsEqualTo(InitialText);
        await Assert.That(type.GetMember(nameof(Run.Text)).UnderlyingMember).IsEqualTo(content.UnderlyingMember);
    }

    /// <summary>Exposes a known public read-only collection and returns the actual owner's collection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TextBlockContentMemberDescribesAndReturnsItsOwnedCollection()
    {
        XamlSchemaContext schema = WpfXamlReader.GetWpfSchemaContext();
        XamlType type = schema.GetXamlType(typeof(TextBlock));
        XamlMember content = type.ContentProperty;
        TextBlock first = new();
        TextBlock second = new();
        object firstCollection = content.Invoker.GetValue(first);
        object secondCollection = content.Invoker.GetValue(second);

        await Assert.That(type.IsUnknown).IsFalse();
        await Assert.That(content.Name).IsEqualTo(nameof(TextBlock.Inlines));
        await Assert.That(content.DeclaringType.UnderlyingType).IsEqualTo(typeof(TextBlock));
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(typeof(InlineCollection));
        await Assert.That(content.Type.IsCollection).IsTrue();
        await Assert.That(content.IsUnknown).IsFalse();
        await Assert.That(content.IsReadOnly).IsTrue();
        await Assert.That(content.IsReadPublic).IsTrue();
        await Assert.That(content.IsWritePublic).IsFalse();
        await Assert.That(content.IsWriteOnly).IsFalse();
        await Assert.That(content.IsAttachable).IsFalse();
        await Assert.That(type.ContentProperty).IsSameReferenceAs(content);
        await Assert.That(schema.GetXamlType(typeof(TextBlock))).IsSameReferenceAs(type);
        await Assert.That(firstCollection).IsNotSameReferenceAs(first.Inlines);
        await Assert.That(content.Invoker.GetValue(first)).IsNotSameReferenceAs(firstCollection);
        await Assert.That(secondCollection).IsNotSameReferenceAs(second.Inlines);
        await Assert.That(ReferenceEquals(firstCollection, secondCollection)).IsFalse();
    }

    /// <summary>Retains the WPF document owners' declared collection content contracts.</summary>
    /// <param name="owner">The exact framework content owner.</param>
    /// <param name="contentName">The WPF content member name.</param>
    /// <param name="collectionType">The public collection type.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Paragraph), nameof(Paragraph.Inlines), typeof(InlineCollection))]
    [Arguments(typeof(FlowDocument), nameof(FlowDocument.Blocks), typeof(BlockCollection))]
    public async Task DocumentContentMetadataExposesKnownPublicReadOnlyCollections(Type owner, string contentName, Type collectionType)
    {
        ContentPropertyAttribute? attribute = owner.GetCustomAttribute<ContentPropertyAttribute>(false);
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(owner);
        XamlMember content = type.ContentProperty;
        object target = type.Invoker.CreateInstance([]);
        object collection = content.Invoker.GetValue(target);

        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.Name).IsEqualTo(contentName);
        await Assert.That(content.Name).IsEqualTo(contentName);
        await Assert.That(content.DeclaringType.UnderlyingType).IsEqualTo(owner);
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(collectionType);
        await Assert.That(content.Type.IsCollection).IsTrue();
        await Assert.That(content.IsUnknown).IsFalse();
        await Assert.That(content.IsReadOnly).IsTrue();
        await Assert.That(content.IsReadPublic).IsTrue();
        await Assert.That(content.IsWritePublic).IsFalse();
        await Assert.That(content.IsWriteOnly).IsFalse();
        await Assert.That(collection.GetType()).IsEqualTo(collectionType);
        if (owner == typeof(Paragraph))
        {
            await Assert.That(content.Invoker.GetValue(target)).IsNotSameReferenceAs(collection);
            await Assert.That(type.GetMember(contentName).Invoker.GetValue(target)).IsNotSameReferenceAs(collection);
        }
        else
        {
            await Assert.That(content.Invoker.GetValue(target)).IsSameReferenceAs(collection);
            await Assert.That(type.GetMember(contentName).Invoker.GetValue(target)).IsSameReferenceAs(collection);
        }
    }

    /// <summary>Materializes plain text through fresh schema views while retaining the same run and owner.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContentGetterMaterializesPlainTextWithoutReplacingItsRun()
    {
        TextBlock target = new() { Text = InitialText };
        XamlMember content = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(TextBlock)).ContentProperty;
        var before = LogicalTreeHelper.GetChildren(target).GetEnumerator();
        await Assert.That(before.MoveNext()).IsTrue();
        await Assert.That(before.Current).IsEqualTo(InitialText);
        await Assert.That(before.MoveNext()).IsFalse();

        var collection = (InlineCollection)content.Invoker.GetValue(target);
        await Assert.That(collection.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(collection[0]).IsTypeOf<Run>();
        var run = (Run)collection[0];
        await Assert.That(run.Text).IsEqualTo(InitialText);
        await Assert.That(run.Parent).IsSameReferenceAs(target);
        var nextView = (InlineCollection)content.Invoker.GetValue(target);
        await Assert.That(nextView).IsNotSameReferenceAs(collection);
        await Assert.That(nextView[0]).IsSameReferenceAs(run);
        await Assert.That(collection[0]).IsSameReferenceAs(run);
        await Assert.That(target.Text).IsEqualTo(InitialText);
    }
}
