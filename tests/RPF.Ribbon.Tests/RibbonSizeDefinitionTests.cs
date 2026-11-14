// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the descriptions of the sizes of ribbon groups and of the controls inside them.</summary>
public sealed class RibbonSizeDefinitionTests
{
    /// <summary>A width in units.</summary>
    private const double Units = 40;

    /// <summary>Verifies a control size starts with a large image, a label, an automatic width and no width limits.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ControlSizeStartsLargeWithALabel()
    {
        var definition = new RibbonControlSizeDefinition();

        await Assert.That(definition.ImageSize).IsEqualTo(RibbonImageSize.Large);
        await Assert.That(definition.IsLabelVisible).IsTrue();
        await Assert.That(definition.IsCollapsed).IsFalse();
        await Assert.That(definition.Width).IsEqualTo(RibbonControlLength.Auto);
        await Assert.That(definition.MinWidth).IsEqualTo(new(0));
        await Assert.That(definition.MaxWidth).IsEqualTo(new(double.PositiveInfinity));
    }

    /// <summary>Verifies the widths take the lengths WPF allows and refuse the others.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WidthsAreValidated()
    {
        var definition = new RibbonControlSizeDefinition
        {
            Width = new(1, RibbonControlLengthUnitType.Star),
            MinWidth = new(Units),
            MaxWidth = new(0),
        };
        definition.Width = new(Units, RibbonControlLengthUnitType.Item);

        await Assert.That(definition.Width.Value).IsEqualTo(Units);
        await Assert.That(definition.MinWidth.Value).IsEqualTo(Units);
        await Assert.That(definition.MaxWidth.Value).IsEqualTo(0);
        await Assert.That(() => definition.Width = new(0)).Throws<ArgumentException>();
        await Assert.That(() => definition.Width = new(double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => definition.MinWidth = RibbonControlLength.Auto).Throws<ArgumentException>();
        await Assert.That(() => definition.MinWidth = new(1, RibbonControlLengthUnitType.Star)).Throws<ArgumentException>();
        await Assert.That(() => definition.MinWidth = new(double.PositiveInfinity)).Throws<ArgumentException>();
        await Assert.That(() => definition.MaxWidth = RibbonControlLength.Auto).Throws<ArgumentException>();
        await Assert.That(() => definition.MaxWidth = new(1, RibbonControlLengthUnitType.Star)).Throws<ArgumentException>();
    }

    /// <summary>Verifies copies of the definitions and of their collections keep their types and their values.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CopiesKeepTypesAndValues()
    {
        var group = new RibbonGroupSizeDefinition { IsCollapsed = true };
        group.ControlSizeDefinitions.Add(new() { ImageSize = RibbonImageSize.Small, IsLabelVisible = false, MinWidth = new(Units) });
        var template = new RibbonGroupTemplateSizeDefinition { ContentTemplate = new() };
        RibbonGroupSizeDefinitionBaseCollection sizes = [group, template];

        var copy = sizes.Clone();
        var groupCopy = copy[0] as RibbonGroupSizeDefinition;
        var templateCopy = copy[1] as RibbonGroupTemplateSizeDefinition;

        await Assert.That(copy).IsTypeOf<RibbonGroupSizeDefinitionBaseCollection>();
        await Assert.That(groupCopy).IsNotNull();
        await Assert.That(ReferenceEquals(groupCopy, group)).IsFalse();
        await Assert.That(groupCopy!.IsCollapsed).IsTrue();
        await Assert.That(groupCopy.ControlSizeDefinitions).IsTypeOf<RibbonControlSizeDefinitionCollection>();
        await Assert.That(groupCopy.ControlSizeDefinitions.Count).IsEqualTo(1);
        await Assert.That(groupCopy.ControlSizeDefinitions[0].ImageSize).IsEqualTo(RibbonImageSize.Small);
        await Assert.That(groupCopy.ControlSizeDefinitions[0].IsLabelVisible).IsFalse();
        await Assert.That(groupCopy.ControlSizeDefinitions[0].MinWidth.Value).IsEqualTo(Units);
        await Assert.That(templateCopy).IsNotNull();
        await Assert.That(templateCopy!.ContentTemplate).IsSameReferenceAs(template.ContentTemplate);
    }

    /// <summary>Verifies a group size starts expanded with an empty collection of its own, and a template size starts without a template.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GroupSizesStartEmpty()
    {
        var first = new RibbonGroupSizeDefinition();
        var second = new RibbonGroupSizeDefinition();
        var template = new RibbonGroupTemplateSizeDefinition();

        await Assert.That(first.IsCollapsed).IsFalse();
        await Assert.That(first.ControlSizeDefinitions.Count).IsEqualTo(0);
        await Assert.That(ReferenceEquals(first.ControlSizeDefinitions, second.ControlSizeDefinitions)).IsFalse();
        await Assert.That(template.ContentTemplate).IsNull();
        await Assert.That(template.IsCollapsed).IsFalse();
    }
}
