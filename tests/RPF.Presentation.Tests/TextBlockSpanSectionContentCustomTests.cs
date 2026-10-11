// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Protects custom collection-named scalar members from canonical content shortcuts.</summary>
[NotInParallel]
public sealed class TextBlockSpanSectionContentCustomTests
{
    /// <summary>The custom root namespace declaration.</summary>
    private const string CustomNamespace = "xmlns='clr-namespace:RPF.Presentation.Tests;assembly=RPF.Presentation.Tests'";

    /// <summary>Retains a custom hidden member's converter and storage without populating the base collection.</summary>
    /// <param name="ownerType">The custom content owner.</param>
    /// <param name="memberName">The hidden content property.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(TextBlockSpanSectionContentHiddenSpan), nameof(Span.Inlines))]
    [Arguments(typeof(TextBlockSpanSectionContentHiddenSection), nameof(Section.Blocks))]
    public async Task HiddenMembersKeepCustomConversionAndIndependentStorage(Type ownerType, string memberName)
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(ownerType);
        XamlMember content = type.ContentProperty;
        object result = WpfXamlReader.Parse($"<{ownerType.Name} {CustomNamespace}>{TextBlockNativeContentConverter.Token}</{ownerType.Name}>");

        await Assert.That(result.GetType()).IsEqualTo(ownerType);
        await Assert.That(content.Name).IsEqualTo(memberName);
        await Assert.That(content.UnderlyingMember.DeclaringType).IsEqualTo(ownerType);
        await Assert.That(content.Type.UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(content.IsReadOnly).IsFalse();
        await Assert.That(content.TypeConverter.ConverterType).IsEqualTo(typeof(TextBlockNativeContentConverter));
        await Assert.That(content.Invoker.GetValue(result)).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
        if (result is TextBlockSpanSectionContentHiddenSpan span)
        {
            await Assert.That(span.Inlines).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
            await Assert.That(((Span)span).Inlines.Count).IsEqualTo(0);
        }
        else
        {
            var section = (TextBlockSpanSectionContentHiddenSection)result;
            await Assert.That(section.Blocks).IsEqualTo(TextBlockNativeContentConverter.ConvertedText);
            await Assert.That(((Section)section).Blocks.Count).IsEqualTo(0);
        }
    }
}
