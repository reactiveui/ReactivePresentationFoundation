// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Preserves custom content-member declarations when canonical collection metadata is available.</summary>
[NotInParallel]
public sealed class TextBlockNativeContentCustomTests
{
    /// <summary>The custom root namespace declaration.</summary>
    private const string CustomNamespace = "xmlns='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests'";

    /// <summary>The framework namespace declaration for nested Run elements.</summary>
    private const string FrameworkNamespace = "xmlns:p='http://schemas.microsoft.com/winfx/2006/xaml/presentation'";

    /// <summary>The number of children in an inherited canonical collection.</summary>
    private const int SingleInlineCount = 1;

    /// <summary>Retains the custom member, conversion and value without populating the base collection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HiddenInlinesMemberRetainsItsConverterAndOwnStorageDuringPublicParse()
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(TextBlockNativeContentHiddenTarget));
        XamlMember member = type.ContentProperty;
        object result = WpfXamlReader.Parse($"<TextBlockNativeContentHiddenTarget {CustomNamespace}>{TextBlockNativeContentConverter.Token}</TextBlockNativeContentHiddenTarget>");

        await Assert.That(result).IsTypeOf<TextBlockNativeContentHiddenTarget>();
        var target = (TextBlockNativeContentHiddenTarget)result;
        await Assert.That(member.Name).IsEqualTo(nameof(TextBlock.Inlines));
        await Assert.That(member.UnderlyingMember.DeclaringType).IsEqualTo(typeof(TextBlockNativeContentHiddenTarget));
        await Assert.That(member.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(member.IsReadOnly).IsFalse();
        await Assert.That(member.TypeConverter.ConverterType).IsEqualTo(typeof(TextBlockNativeContentConverter));
        await Assert.That(target.Inlines).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
        await Assert.That(member.Invoker.GetValue(target)).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
        await Assert.That(((TextBlock)target).Inlines.Count).IsEqualTo(0);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Uses the inherited canonical collection while preserving custom root construction.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InheritedInlinesMemberPopulatesTheDerivedOwnersCanonicalCollection()
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(TextBlockNativeContentInheritedTarget));
        XamlMember member = type.ContentProperty;
        object result = WpfXamlReader.Parse($"<TextBlockNativeContentInheritedTarget {CustomNamespace} {FrameworkNamespace}><p:Run>derived content</p:Run></TextBlockNativeContentInheritedTarget>");

        await Assert.That(result).IsTypeOf<TextBlockNativeContentInheritedTarget>();
        var target = (TextBlockNativeContentInheritedTarget)result;
        await Assert.That(member.Name).IsEqualTo(nameof(TextBlock.Inlines));
        await Assert.That(member.UnderlyingMember.DeclaringType).IsEqualTo(typeof(TextBlock));
        await Assert.That(member.Type.UnderlyingType).IsEqualTo(typeof(InlineCollection));
        await Assert.That(member.IsReadOnly).IsTrue();
        var view = (InlineCollection)member.Invoker.GetValue(target);
        await Assert.That(view).IsNotSameReferenceAs(target.Inlines);
        await Assert.That(target.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(target.Inlines[0]).IsTypeOf<Run>();
        var run = (Run)target.Inlines[0];
        await Assert.That(view[0]).IsSameReferenceAs(run);
        await Assert.That(run.Text).IsEqualTo("derived content");
        await Assert.That(run.Parent).IsSameReferenceAs(target);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }
}
