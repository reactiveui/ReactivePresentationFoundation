// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the style a coerce callback of the style property produces is the effective style and stays it.</summary>
[NotInParallel]
public sealed class StyleCoercionTests
{
    /// <summary>The tag the style of the source property gives the element.</summary>
    private const string FromSource = "source";

    /// <summary>The tag the changed style of the source property gives the element.</summary>
    private const string FromChangedSource = "changed";

    /// <summary>The tag the implicit style gives the element.</summary>
    private const string FromImplicit = "implicit";

    /// <summary>The tag a style of an unrelated resource gives the element.</summary>
    private const string FromResource = "resource";

    /// <summary>The number of style changes of the notification test.</summary>
    private const int ThreeChanges = 3;

    /// <summary>Verifies the style of the source property is the style of the element and applies its setters.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercedStyleIsTheStyleOfTheElement()
    {
        var element = new SourcedElement();
        var style = CreateStyle(FromSource);

        element.SetValue(SourcedElement.SourceProperty, style);

        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.GetValue(FrameworkElement.StyleProperty)).IsSameReferenceAs(style);
        await Assert.That(element.Tag).IsEqualTo(FromSource);
    }

    /// <summary>Verifies a layout pass keeps the coerced style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercedStyleSurvivesLayout()
    {
        var element = new SourcedElement();
        var style = CreateStyle(FromSource);
        element.SetValue(SourcedElement.SourceProperty, style);

        element.UpdateLayout();

        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.Tag).IsEqualTo(FromSource);
    }

    /// <summary>Verifies a change of resources keeps the coerced style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercedStyleSurvivesAResourceChange()
    {
        var element = new SourcedElement();
        var style = CreateStyle(FromSource);
        element.SetValue(SourcedElement.SourceProperty, style);

        element.Resources["unrelated"] = CreateStyle(FromResource);
        element.Resources[typeof(SourcedElement)] = CreateStyle(FromImplicit);
        element.UpdateLayout();
        element.Resources.Remove(typeof(SourcedElement));

        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.Tag).IsEqualTo(FromSource);
    }

    /// <summary>Verifies the style changes when the source changes and the style property is coerced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercedStyleFollowsTheSource()
    {
        var element = new SourcedElement();
        var style = CreateStyle(FromSource);
        var changed = CreateStyle(FromChangedSource);
        element.SetValue(SourcedElement.SourceProperty, style);

        element.SetValue(SourcedElement.SourceProperty, changed);
        element.UpdateLayout();

        await Assert.That(element.Style).IsSameReferenceAs(changed);
        await Assert.That(element.Tag).IsEqualTo(FromChangedSource);
    }

    /// <summary>Verifies clearing the source returns to the implicit style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheSourceReturnsToTheImplicitStyle()
    {
        var element = new SourcedElement();
        var implicitStyle = CreateStyle(FromImplicit);
        element.Resources[typeof(SourcedElement)] = implicitStyle;
        var style = CreateStyle(FromSource);
        element.SetValue(SourcedElement.SourceProperty, style);
        var coerced = (element.Style, element.Tag);

        element.ClearValue(SourcedElement.SourceProperty);
        element.UpdateLayout();

        await Assert.That(coerced.Style).IsSameReferenceAs(style);
        await Assert.That(coerced.Tag).IsEqualTo(FromSource);
        await Assert.That(element.Style).IsSameReferenceAs(implicitStyle);
        await Assert.That(element.Tag).IsEqualTo(FromImplicit);
    }

    /// <summary>Verifies clearing the source without a style in the resources leaves no style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheSourceWithoutAnImplicitStyleLeavesNoStyle()
    {
        var element = new SourcedElement();
        element.SetValue(SourcedElement.SourceProperty, CreateStyle(FromSource));

        element.ClearValue(SourcedElement.SourceProperty);

        await Assert.That(element.Style).IsNull();
        await Assert.That(element.Tag).IsNull();
    }

    /// <summary>Verifies the style property notifies once for each change of the coerced style with the effective values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleChangedIsRaisedWithTheCoercedValues()
    {
        var element = new SourcedElement();
        var style = CreateStyle(FromSource);
        var changed = CreateStyle(FromChangedSource);

        element.SetValue(SourcedElement.SourceProperty, style);
        element.SetValue(SourcedElement.SourceProperty, changed);
        element.ClearValue(SourcedElement.SourceProperty);

        await Assert.That(element.StyleChanges.Count).IsEqualTo(ThreeChanges);
        await Assert.That(element.StyleChanges[0]).IsEqualTo((null, style));
        await Assert.That(element.StyleChanges[1]).IsEqualTo((style, changed));
        await Assert.That(element.StyleChanges[2]).IsEqualTo((changed, null));
    }

    /// <summary>Verifies a style taken over during a transfer, as the ribbon does for the header of a tab, is the style of the element and survives a layout pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransferredStyleIsTheStyleOfTheElementAndSurvivesLayout()
    {
        var element = new TransferringElement();
        var style = CreateStyle(FromSource);
        var changed = CreateStyle(FromChangedSource);

        element.SetValue(TransferringElement.SourceProperty, style);
        element.TransferStyle();
        var transferred = (element.Style, element.Tag);
        element.UpdateLayout();
        var afterLayout = (element.Style, element.Tag);
        element.Resources["unrelated"] = CreateStyle(FromResource);
        element.UpdateLayout();
        var afterResources = (element.Style, element.Tag);
        element.SetValue(TransferringElement.SourceProperty, changed);
        element.TransferStyle();
        element.UpdateLayout();
        var afterChange = (element.Style, element.Tag);
        element.ClearValue(TransferringElement.SourceProperty);
        element.TransferStyle();
        element.UpdateLayout();

        await Assert.That(transferred.Style).IsSameReferenceAs(style);
        await Assert.That(transferred.Tag).IsEqualTo(FromSource);
        await Assert.That(afterLayout.Style).IsSameReferenceAs(style);
        await Assert.That(afterLayout.Tag).IsEqualTo(FromSource);
        await Assert.That(afterResources.Style).IsSameReferenceAs(style);
        await Assert.That(afterResources.Tag).IsEqualTo(FromSource);
        await Assert.That(afterChange.Style).IsSameReferenceAs(changed);
        await Assert.That(afterChange.Tag).IsEqualTo(FromChangedSource);
        await Assert.That(element.Style).IsNull();
        await Assert.That(element.Tag).IsNull();
    }

    /// <summary>Creates a style that sets the tag of an element.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(string tag)
    {
        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, tag));
        return style;
    }

    /// <summary>An element whose style is the style of another property only while the style is transferred, and which transfers it again when the style changes.</summary>
    private sealed class TransferringElement : Border
    {
        /// <summary>The property whose style the element takes.</summary>
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            "Source",
            typeof(Style),
            typeof(TransferringElement),
            new FrameworkPropertyMetadata(null));

        /// <summary>Whether the style is being transferred.</summary>
        private bool _transferring;

        /// <summary>Initializes static members of the <see cref="TransferringElement"/> class.</summary>
        static TransferringElement() => StyleProperty.OverrideMetadata(typeof(TransferringElement), new FrameworkPropertyMetadata(null, OnStyleChanged, CoerceStyle));

        /// <summary>Takes the style of the source property.</summary>
        internal void TransferStyle()
        {
            _transferring = true;
            CoerceValue(StyleProperty);
            _transferring = false;
        }

        /// <summary>Transfers the style again when it changed, as the metadata callback of the style of a ribbon tab header does.</summary>
        /// <param name="d">The element.</param>
        /// <param name="e">The change.</param>
        private static void OnStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((TransferringElement)d).TransferStyle();

        /// <summary>Answers the style of the source property during a transfer, else the style that was set.</summary>
        /// <param name="d">The element.</param>
        /// <param name="baseValue">The style found for the element.</param>
        /// <returns>The style to use.</returns>
        private static object? CoerceStyle(DependencyObject d, object? baseValue) =>
            ((TransferringElement)d)._transferring ? d.GetValue(SourceProperty) ?? baseValue : baseValue;
    }

    /// <summary>An element whose style is coerced to the style of another property when that property has one.</summary>
    private sealed class SourcedElement : Border
    {
        /// <summary>The property whose style the element takes.</summary>
        public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
            "Source",
            typeof(Style),
            typeof(SourcedElement),
            new FrameworkPropertyMetadata(null, OnSourceChanged));

        /// <summary>Initializes static members of the <see cref="SourcedElement"/> class.</summary>
        static SourcedElement() => StyleProperty.OverrideMetadata(typeof(SourcedElement), new FrameworkPropertyMetadata(null, null, CoerceStyle));

        /// <summary>Gets the recorded changes of the style property as old and new style.</summary>
        internal List<(object? Old, object? New)> StyleChanges { get; } = [];

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            _ = e.Property == StyleProperty ? Record(e) : 0;
        }

        /// <summary>Coerces the style when the source changed.</summary>
        /// <param name="d">The element.</param>
        /// <param name="e">The change.</param>
        private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => d.CoerceValue(StyleProperty);

        /// <summary>Takes the style of the source property when it has one.</summary>
        /// <param name="d">The element.</param>
        /// <param name="baseValue">The style found for the element.</param>
        /// <returns>The style to use.</returns>
        private static object? CoerceStyle(DependencyObject d, object? baseValue) => d.GetValue(SourceProperty) ?? baseValue;

        /// <summary>Records a change of the style.</summary>
        /// <param name="e">The change.</param>
        /// <returns>Zero.</returns>
        private int Record(DependencyPropertyChangedEventArgs e)
        {
            StyleChanges.Add((e.OldValue, e.NewValue));
            return 0;
        }
    }
}
