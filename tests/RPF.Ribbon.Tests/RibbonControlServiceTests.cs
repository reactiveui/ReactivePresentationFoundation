// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the attached properties and the attached event the ribbon controls share.</summary>
public sealed class RibbonControlServiceTests
{
    /// <summary>A label.</summary>
    private const string Paste = "Paste";

    /// <summary>The number of elements that listen in the handler test.</summary>
    private const int Handlers = 2;

    /// <summary>A corner radius.</summary>
    private const double Radius = 3;

    /// <summary>Verifies the plain properties start empty and hand back what is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PlainPropertiesRoundTrip()
    {
        var element = new UIElement();
        var image = new DrawingImage();
        var brush = Brushes.Red;
        var size = new RibbonControlSizeDefinition();
        string?[] startTexts =
        [
            RibbonControlService.GetLabel(element),
            RibbonControlService.GetToolTipTitle(element),
            RibbonControlService.GetToolTipDescription(element),
            RibbonControlService.GetToolTipFooterTitle(element),
            RibbonControlService.GetToolTipFooterDescription(element),
        ];
        Brush?[] startBrushes = ReadBrushes(element);
        var startRadius = RibbonControlService.GetCornerRadius(element);
        RibbonControlService.SetToolTipTitle(element, "Title");
        RibbonControlService.SetToolTipDescription(element, "Description");
        RibbonControlService.SetToolTipFooterTitle(element, "Footer");
        RibbonControlService.SetToolTipFooterDescription(element, "Footer description");
        RibbonControlService.SetToolTipImageSource(element, image);
        RibbonControlService.SetToolTipFooterImageSource(element, image);
        RibbonControlService.SetMouseOverBorderBrush(element, brush);
        RibbonControlService.SetMouseOverBackground(element, brush);
        RibbonControlService.SetPressedBorderBrush(element, brush);
        RibbonControlService.SetPressedBackground(element, brush);
        RibbonControlService.SetCheckedBackground(element, brush);
        RibbonControlService.SetCheckedBorderBrush(element, brush);
        RibbonControlService.SetFocusedBackground(element, brush);
        RibbonControlService.SetFocusedBorderBrush(element, brush);
        RibbonControlService.SetCornerRadius(element, new(Radius));
        RibbonControlService.SetQuickAccessToolBarControlSizeDefinition(element, size);
        RibbonControlService.SetCanAddToQuickAccessToolBarDirectly(element, true);
        string[] texts =
        [
            RibbonControlService.GetToolTipTitle(element),
            RibbonControlService.GetToolTipDescription(element),
            RibbonControlService.GetToolTipFooterTitle(element),
            RibbonControlService.GetToolTipFooterDescription(element),
        ];

        await Assert.That(startTexts).DoesNotContain(static text => text is not null);
        await Assert.That(startBrushes).DoesNotContain(static start => start is not null);
        await Assert.That(startRadius).IsEqualTo(default(CornerRadius));
        await Assert.That(texts).IsEquivalentTo(["Title", "Description", "Footer", "Footer description"]);
        await Assert.That(RibbonControlService.GetToolTipImageSource(element)).IsSameReferenceAs(image);
        await Assert.That(RibbonControlService.GetToolTipFooterImageSource(element)).IsSameReferenceAs(image);
        await Assert.That(ReadBrushes(element)).DoesNotContain(static set => !ReferenceEquals(set, Brushes.Red));
        await Assert.That(RibbonControlService.GetCornerRadius(element)).IsEqualTo(new(Radius));
        await Assert.That(RibbonControlService.GetQuickAccessToolBarControlSizeDefinition(element)).IsSameReferenceAs(size);
        await Assert.That(RibbonControlService.GetCanAddToQuickAccessToolBarDirectly(element)).IsTrue();
        await Assert.That(static () => RibbonControlService.GetLabel(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => RibbonControlService.SetLabel(null!, Paste)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the default size of a control shows the images and the label the control has, and the size of the control follows it until one is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultSizeFollowsImagesAndLabel()
    {
        var element = new UIElement();
        var other = new UIElement();
        List<(RibbonImageSize Image, bool Label)> seen = [];
        RibbonControlService.SetLabel(element, Paste);
        Record(element, seen);
        RibbonControlService.SetSmallImageSource(element, new DrawingImage());
        Record(element, seen);
        RibbonControlService.SetLargeImageSource(element, new DrawingImage());
        Record(element, seen);
        RibbonControlService.SetLabel(element, string.Empty);
        Record(element, seen);
        RibbonControlService.SetLargeImageSource(element, null);
        RibbonControlService.SetSmallImageSource(element, null);
        Record(element, seen);
        RibbonControlService.SetLabel(other, Paste);
        RibbonControlService.SetLabel(element, Paste);
        var shared = RibbonControlService.GetDefaultControlSizeDefinition(element);
        var explicitSize = new RibbonControlSizeDefinition { ImageSize = RibbonImageSize.Small };
        RibbonControlService.SetControlSizeDefinition(element, explicitSize);
        var whileSet = RibbonControlService.GetControlSizeDefinition(element);
        RibbonControlService.SetControlSizeDefinition(element, null);
        var ownDefault = new RibbonControlSizeDefinition { IsLabelVisible = false };
        RibbonControlService.SetDefaultControlSizeDefinition(other, ownDefault);

        await Assert.That(seen).IsEquivalentTo(
        [
            (RibbonImageSize.Collapsed, true),
            (RibbonImageSize.Small, true),
            (RibbonImageSize.Large, true),
            (RibbonImageSize.Large, false),
            (RibbonImageSize.Collapsed, false),
        ]);
        await Assert.That(shared.IsFrozen).IsTrue();
        await Assert.That(whileSet).IsSameReferenceAs(explicitSize);
        await Assert.That(RibbonControlService.GetControlSizeDefinition(element)).IsSameReferenceAs(shared);
        await Assert.That(RibbonControlService.GetDefaultControlSizeDefinition(other)).IsSameReferenceAs(ownDefault);
        await Assert.That(RibbonControlService.GetControlSizeDefinition(other)).IsSameReferenceAs(ownDefault);
    }

    /// <summary>Verifies a control with a command is identified by its command in the quick access toolbar unless an identifier is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task QuickAccessToolBarIdFallsBackToTheCommand()
    {
        var command = new RoutedCommand();
        var button = new Button { Command = command };
        var plain = new UIElement();
        button.CoerceValue(RibbonControlService.QuickAccessToolBarIdProperty);
        plain.CoerceValue(RibbonControlService.QuickAccessToolBarIdProperty);
        var fallback = RibbonControlService.GetQuickAccessToolBarId(button);
        RibbonControlService.SetQuickAccessToolBarId(button, Paste);
        var identifier = RibbonControlService.GetQuickAccessToolBarId(button);
        RibbonControlService.SetQuickAccessToolBarId(button, null);

        await Assert.That(fallback).IsSameReferenceAs(command);
        await Assert.That(identifier).IsEqualTo(Paste);
        await Assert.That(RibbonControlService.GetQuickAccessToolBarId(button)).IsSameReferenceAs(command);
        await Assert.That(RibbonControlService.GetQuickAccessToolBarId(plain)).IsNull();
    }

    /// <summary>Verifies the read-only properties start unset, cannot be set from outside, and the ribbon is inherited down the tree.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadOnlyPropertiesAreProtected()
    {
        var element = new UIElement();
        DependencyProperty[] properties =
        [
            RibbonControlService.RibbonProperty,
            RibbonControlService.IsInControlGroupProperty,
            RibbonControlService.IsInQuickAccessToolBarProperty,
            RibbonControlService.ShowKeyboardCuesProperty,
        ];
        var readOnly = 0;
        foreach (var property in properties)
        {
            readOnly += property.ReadOnly ? 1 : 0;
        }

        await Assert.That(readOnly).IsEqualTo(properties.Length);
        await Assert.That(RibbonControlService.GetRibbon(element)).IsNull();
        await Assert.That(RibbonControlService.GetIsInControlGroup(element)).IsFalse();
        await Assert.That(RibbonControlService.GetIsInQuickAccessToolBar(element)).IsFalse();
        await Assert.That(RibbonControlService.GetShowKeyboardCues(element)).IsFalse();
        await Assert.That(((FrameworkPropertyMetadata)RibbonControlService.RibbonProperty.DefaultMetadata).Inherits).IsTrue();
        await Assert.That(() => element.SetValue(RibbonControlService.IsInControlGroupProperty, true)).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies the dismiss popup event can be listened to on elements and on content elements, and no longer after the handler is removed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DismissPopupHandlersAreAddedAndRemoved()
    {
        var element = new UIElement();
        var content = new FrameworkContentElement();
        var count = 0;
        RibbonDismissPopupEventHandler handler = (_, _) => count++;
        RibbonControlService.AddDismissPopupHandler(element, handler);
        RibbonControlService.AddDismissPopupHandler(content, handler);
        RibbonControlService.AddDismissPopupHandler(new(), handler);
        element.RaiseEvent(new RibbonDismissPopupEventArgs());
        content.RaiseEvent(new RibbonDismissPopupEventArgs());
        var whileAdded = count;
        RibbonControlService.RemoveDismissPopupHandler(element, handler);
        RibbonControlService.RemoveDismissPopupHandler(content, handler);
        element.RaiseEvent(new RibbonDismissPopupEventArgs());
        content.RaiseEvent(new RibbonDismissPopupEventArgs());

        await Assert.That(whileAdded).IsEqualTo(Handlers);
        await Assert.That(count).IsEqualTo(whileAdded);
        await Assert.That(RibbonControlService.DismissPopupEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Bubble);
    }

    /// <summary>Reads the state brushes of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The brushes.</returns>
    private static Brush?[] ReadBrushes(UIElement element) =>
    [
        RibbonControlService.GetMouseOverBorderBrush(element),
        RibbonControlService.GetMouseOverBackground(element),
        RibbonControlService.GetPressedBorderBrush(element),
        RibbonControlService.GetPressedBackground(element),
        RibbonControlService.GetCheckedBackground(element),
        RibbonControlService.GetCheckedBorderBrush(element),
        RibbonControlService.GetFocusedBackground(element),
        RibbonControlService.GetFocusedBorderBrush(element),
    ];

    /// <summary>Records what the size of a control shows, after checking that it is the default size.</summary>
    /// <param name="element">The control.</param>
    /// <param name="seen">The record.</param>
    private static void Record(UIElement element, List<(RibbonImageSize Image, bool Label)> seen)
    {
        var size = RibbonControlService.GetControlSizeDefinition(element);
        if (!ReferenceEquals(size, RibbonControlService.GetDefaultControlSizeDefinition(element)))
        {
            throw new InvalidOperationException("The size of the control is not its default size.");
        }

        seen.Add((size.ImageSize, size.IsLabelVisible));
    }
}
