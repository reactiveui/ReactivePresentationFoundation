// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks placeholder content, initialization, and ordinary template behavior.</summary>
[NotInParallel]
public sealed class AdornedElementPlaceholderTests
{
    /// <summary>The native diagnostic for an absent visual child.</summary>
    private const string InvalidVisualIndexMessage =
        "Specified index is out of range or child at index is null. " +
        "Do not call this method if VisualChildrenCount returns zero, indicating that the Visual has no children.";

    /// <summary>Invalid indices preserve the native diagnostic, parameter name, and actual value.</summary>
    /// <param name="index">The invalid visual index.</param>
    /// <param name="hasChild">Whether index zero contains a child.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(-1, false)]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(-1, true)]
    [Arguments(1, true)]
    public async Task InvalidVisualIndexPreservesNativeException(int index, bool hasChild)
    {
        var placeholder = new VisualChildProbe();
        placeholder.BeginInit();
        if (hasChild)
        {
            placeholder.Child = new Border();
        }

        var failure = await Assert.That(() => placeholder.GetChild(index)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(failure!.ParamName).IsEqualTo("index");
        await Assert.That(failure.ActualValue).IsEqualTo(index);
        await Assert.That(failure.Message).IsEqualTo(
            $"{InvalidVisualIndexMessage} (Parameter 'index'){Environment.NewLine}Actual value was {index}.");
    }

    /// <summary>Standalone initialization rejects a missing template after committing its state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandaloneInitializationRequiresTemplate()
    {
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();

        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.Child).IsNull();
        await Assert.That(placeholder.EndInit).Throws<InvalidOperationException>();
        await Assert.That(placeholder.IsInitialized).IsTrue();
    }

    /// <summary>Markup accepts null content and whitespace but rejects text and nonvisual objects.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupAcceptsOnlyVisualContent()
    {
        var placeholder = new AdornedElementPlaceholder();
        var content = (IAddChild)placeholder;
        content.AddChild(null!);
        content.AddText(null!);
        content.AddText(" \t\r\n");

        await Assert.That(placeholder.Child).IsNull();
        var childFailure = await Assert.That(() => content.AddChild(new())).Throws<ArgumentException>();
        await Assert.That(childFailure!.ParamName).IsEqualTo("value");
        await Assert.That(childFailure.Message).IsEqualTo("Parameter is unexpected type 'System.Object'. Expected type is 'System.Windows.UIElement'. (Parameter 'value')");
        var textFailure = await Assert.That(() => content.AddText("content")).Throws<ArgumentException>();
        await Assert.That(textFailure!.ParamName).IsNull();
        await Assert.That(textFailure.Message).IsEqualTo("'content' text cannot be added because text is not valid in this element.");
    }

    /// <summary>Content replacement keeps one logical and visual child while initialization is pending.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ChildReplacementUpdatesBothTrees()
    {
        var placeholder = new AdornedElementPlaceholder();
        placeholder.BeginInit();
        var first = new Border();
        var second = new Border();
        placeholder.Child = first;

        await Assert.That(VisualTreeHelper.GetChildrenCount(placeholder)).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetChild(placeholder, 0)).IsSameReferenceAs(first);
        await Assert.That(first.Parent).IsSameReferenceAs(placeholder);
        var duplicateFailure = await Assert.That(() => ((IAddChild)placeholder).AddChild(second)).Throws<ArgumentException>();
        await Assert.That(duplicateFailure!.ParamName).IsNull();
        await Assert.That(duplicateFailure.Message).IsEqualTo(
            "'System.Windows.Controls.AdornedElementPlaceholder' already has a child and cannot add 'System.Windows.Controls.Border'. " +
            "'System.Windows.Controls.AdornedElementPlaceholder' can accept only one child.");
        var children = LogicalTreeHelper.GetChildren(placeholder).GetEnumerator();
        await Assert.That(children.Current).IsNull();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(first);
        await Assert.That(children.MoveNext()).IsFalse();
        await Assert.That(children.Current).IsNull();
        children.Reset();
        await Assert.That(children.Current).IsNull();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(first);

        placeholder.Child = second;
        await Assert.That(first.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetParent(first)).IsNull();
        await Assert.That(second.Parent).IsSameReferenceAs(placeholder);
        await Assert.That(VisualTreeHelper.GetChild(placeholder, 0)).IsSameReferenceAs(second);
        children.Reset();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(first);

        placeholder.Child = null!;
        await Assert.That(second.Parent).IsNull();
        await Assert.That(VisualTreeHelper.GetChildrenCount(placeholder)).IsEqualTo(0);
        await Assert.That(LogicalTreeHelper.GetChildren(placeholder).GetEnumerator().MoveNext()).IsFalse();
        await Assert.That(() => VisualTreeHelper.GetChild(placeholder, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>An ordinary control template initializes its placeholder but does not adorn an element.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OrdinaryTemplatePlaceholderMeasuresToZero()
    {
        var factory = new FrameworkElementFactory(typeof(AdornedElementPlaceholder));
        var childFactory = new FrameworkElementFactory(typeof(Border));
        const double ChildWidth = 80;
        const double ChildHeight = 30;
        childFactory.SetValue(FrameworkElement.WidthProperty, ChildWidth);
        childFactory.SetValue(FrameworkElement.HeightProperty, ChildHeight);
        factory.AppendChild(childFactory);
        var template = new ControlTemplate(typeof(Control)) { VisualTree = factory };
        var control = new Control { Template = template };

        await Assert.That(control.ApplyTemplate()).IsTrue();
        var placeholder = (AdornedElementPlaceholder)VisualTreeHelper.GetChild(control, 0);
        control.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        await Assert.That(placeholder.TemplatedParent).IsSameReferenceAs(control);
        await Assert.That(placeholder.IsInitialized).IsTrue();
        await Assert.That(placeholder.AdornedElement).IsNull();
        await Assert.That(placeholder.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(placeholder.Child.IsMeasureValid).IsFalse();
    }

    /// <summary>Exposes the protected visual contract without an intervening helper's validation.</summary>
    private sealed class VisualChildProbe : AdornedElementPlaceholder
    {
        /// <summary>Gets the visual child through the placeholder's actual override.</summary>
        /// <param name="index">The requested visual index.</param>
        /// <returns>The visual at the requested index.</returns>
        internal Visual GetChild(int index) => GetVisualChild(index);
    }
}
