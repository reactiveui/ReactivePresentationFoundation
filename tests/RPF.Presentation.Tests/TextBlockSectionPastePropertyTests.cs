// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF clipboard marker's ordinary property and schema contracts.</summary>
[NotInParallel]
public sealed class TextBlockSectionPastePropertyTests
{
    /// <summary>Keeps the default and both assignments independent for each section.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultsAndRoundTripsRemainIndependentOfChildrenAndOtherSections()
    {
        Section first = new();
        Section second = new(new Paragraph(new Run("content")));
        await Assert.That(first.HasTrailingParagraphBreakOnPaste).IsTrue();
        await Assert.That(second.HasTrailingParagraphBreakOnPaste).IsTrue();

        first.HasTrailingParagraphBreakOnPaste = false;
        await Assert.That(first.HasTrailingParagraphBreakOnPaste).IsFalse();
        await Assert.That(second.HasTrailingParagraphBreakOnPaste).IsTrue();
        second.HasTrailingParagraphBreakOnPaste = false;
        first.HasTrailingParagraphBreakOnPaste = true;
        await Assert.That(first.HasTrailingParagraphBreakOnPaste).IsTrue();
        await Assert.That(second.HasTrailingParagraphBreakOnPaste).IsFalse();
        second.HasTrailingParagraphBreakOnPaste = true;
        await Assert.That(second.HasTrailingParagraphBreakOnPaste).IsTrue();
        await Assert.That(second.Blocks.Count).IsEqualTo(1);
    }

    /// <summary>Retains the public CLR shape and the pinned WPF serialization metadata.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PublicPropertyIsWritableBooleanWithHiddenSerializationAndTrueDefault()
    {
        PropertyInfo property = typeof(Section).GetProperty(nameof(Section.HasTrailingParagraphBreakOnPaste))!;
        DesignerSerializationVisibilityAttribute? serialization = property.GetCustomAttribute<DesignerSerializationVisibilityAttribute>();
        DefaultValueAttribute? defaultValue = property.GetCustomAttribute<DefaultValueAttribute>();

        await Assert.That(property.DeclaringType).IsEqualTo(typeof(Section));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod!.IsPublic).IsTrue();
        await Assert.That(property.GetMethod.IsVirtual).IsFalse();
        await Assert.That(property.SetMethod.IsVirtual).IsFalse();
        await Assert.That(serialization).IsNotNull();
        await Assert.That(serialization!.Visibility).IsEqualTo(DesignerSerializationVisibility.Hidden);
        await Assert.That(defaultValue).IsNotNull();
        await Assert.That((bool)defaultValue!.Value!).IsTrue();
        await Assert.That(typeof(Section).GetField($"{nameof(Section.HasTrailingParagraphBreakOnPaste)}Property", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)).IsNull();
    }

    /// <summary>Lets the canonical schema invoke an ordinary writable Boolean member.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CanonicalSchemaInvokesBooleanGetterAndSetter()
    {
        XamlType type = WpfXamlReader.GetWpfSchemaContext().GetXamlType(typeof(Section));
        XamlMember member = type.GetMember(nameof(Section.HasTrailingParagraphBreakOnPaste));
        Section section = new();

        await Assert.That(member.IsUnknown).IsFalse();
        await Assert.That(member.Type.UnderlyingType).IsEqualTo(typeof(bool));
        await Assert.That(member.IsReadOnly).IsFalse();
        await Assert.That(member.IsReadPublic).IsTrue();
        await Assert.That(member.IsWritePublic).IsTrue();
        await Assert.That(member.IsAttachable).IsFalse();
        await Assert.That((bool)member.Invoker.GetValue(section)).IsTrue();
        member.Invoker.SetValue(section, false);
        await Assert.That(section.HasTrailingParagraphBreakOnPaste).IsFalse();
        member.Invoker.SetValue(section, true);
        await Assert.That((bool)member.Invoker.GetValue(section)).IsTrue();
    }
}
