// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies validation feedback ownership and template lifecycle.</summary>
[NotInParallel]
public sealed class ValidationAdornerTests
{
    /// <summary>The available width for validation feedback layout.</summary>
    private const double LayoutWidth = 100;

    /// <summary>The available height for validation feedback layout.</summary>
    private const double LayoutHeight = 50;

    /// <summary>The WPF visual state group responsible for validation feedback.</summary>
    private const string ValidationStateGroupName = "ValidationStates";

    /// <summary>Feedback persists until the final independent binding error is cleared.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FirstAndLastErrorsOwnOneAdorner()
    {
        var target = new TextBox();
        var decorator = new AdornerDecorator { Child = target };
        var first = Bind(target, TextBox.TextProperty);
        var second = Bind(target, FrameworkElement.TagProperty);
        Invalid(first);
        var original = decorator.AdornerLayer.GetAdorners(target)[0];
        Invalid(second);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target).Length).IsEqualTo(1);
        Validation.ClearInvalid(first);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)[0]).IsSameReferenceAs(original);
        Validation.ClearInvalid(second);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>The default template contains a red one-pixel border and named placeholder.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultTemplateCreatesFeedbackVisuals()
    {
        var template = Validation.GetErrorTemplate(new TextBox());
        var control = new Control { Template = template };
        _ = control.ApplyTemplate();
        var border = (Border)template.FindName(nameof(Border), control);
        var placeholder = (AdornedElementPlaceholder)template.FindName("Placeholder", control);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Red);
        Thickness expectedThickness = new(1);
        await Assert.That(border.BorderThickness).IsEqualTo(expectedThickness);
        await Assert.That(border.Child).IsSameReferenceAs(placeholder);
    }

    /// <summary>Changing feedback template replaces the old adorner and null disables feedback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplateChangeReplacesAndRemovesFeedback()
    {
        var target = new TextBox();
        var decorator = new AdornerDecorator { Child = target };
        Invalid(Bind(target, TextBox.TextProperty));
        var previous = decorator.AdornerLayer.GetAdorners(target)[0];
        ControlTemplate replacement = new(typeof(Control));
        Validation.SetErrorTemplate(target, replacement);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)[0]).IsNotSameReferenceAs(previous);
        Validation.SetErrorTemplate(target, null!);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Changing alternate sites moves feedback and clearing the site restores target feedback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AlternateSiteMovesFeedback()
    {
        var target = new TextBox();
        var site = new Border();
        var panel = new StackPanel();
        _ = panel.Children.Add(target);
        _ = panel.Children.Add(site);
        var decorator = new AdornerDecorator { Child = panel };
        Invalid(Bind(target, TextBox.TextProperty));
        Validation.SetValidationAdornerSite(target, site);
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
        await Assert.That(decorator.AdornerLayer.GetAdorners(site).Length).IsEqualTo(1);
        Validation.SetValidationAdornerSite(target, null);
        await Assert.That(decorator.AdornerLayer.GetAdorners(site)).IsNull();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target).Length).IsEqualTo(1);
    }

    /// <summary>Validation state groups handle feedback without an adorner.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ValidationStateGroupHandlesFeedback()
    {
        var target = new TextBox();
        var decorator = new AdornerDecorator { Child = target };
        _ = VisualStateManager.GetVisualStateGroups(target).Add(new VisualStateGroup { Name = ValidationStateGroupName });
        Invalid(Bind(target, TextBox.TextProperty));
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Validation states on an ordinary visual child do not handle its parent's feedback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OrdinaryChildValidationStatesDoNotSuppressParentFeedback()
    {
        var child = new Border();
        _ = VisualStateManager.GetVisualStateGroups(child).Add(new VisualStateGroup { Name = ValidationStateGroupName });
        var target = new Border { Child = child };
        var decorator = new AdornerDecorator { Child = target };
        Invalid(Bind(target, FrameworkElement.TagProperty));
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target).Length).IsEqualTo(1);
    }

    /// <summary>Validation states on the actual template root handle the control's feedback.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TemplateRootValidationStatesSuppressControlFeedback()
    {
        var root = new Border();
        _ = VisualStateManager.GetVisualStateGroups(root).Add(new VisualStateGroup { Name = ValidationStateGroupName });
        ControlTemplate template = new(typeof(Control)) { Factory = _ => root };
        var target = new Control { Template = template };
        var decorator = new AdornerDecorator { Child = target };
        _ = target.ApplyTemplate();
        Invalid(Bind(target, FrameworkElement.TagProperty));
        await Assert.That(root.TemplatedParent).IsSameReferenceAs(target);
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Clearing errors inside the added notification preserves WPF feedback ordering.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReentrantClearPreservesNativeFeedbackOrdering()
    {
        var target = new TextBox();
        var decorator = new AdornerDecorator { Child = target };
        var expression = Bind(target, TextBox.TextProperty);
        Validation.AddErrorHandler(target, (_, args) =>
        {
            if (args.Action != ValidationErrorEventAction.Added)
            {
                return;
            }

            Validation.ClearInvalid(expression);
        });
        Invalid(expression);
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target).Length).IsEqualTo(1);
    }

    /// <summary>Reintroducing an error during removal preserves WPF feedback ordering.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReentrantReplacementPreservesNativeFeedbackOrdering()
    {
        var target = new TextBox();
        var decorator = new AdornerDecorator { Child = target };
        var expression = Bind(target, TextBox.TextProperty);
        Invalid(expression);
        Validation.AddErrorHandler(target, (_, args) =>
        {
            if (args.Action != ValidationErrorEventAction.Removed)
            {
                return;
            }

            Invalid(expression);
        });
        Validation.ClearInvalid(expression);
        await Assert.That(Validation.GetHasError(target)).IsTrue();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)).IsNull();
    }

    /// <summary>Clearing an error after visual detachment preserves native layer ownership.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DetachedTargetPreservesNativeLayerFeedback()
    {
        var target = new TextBox();
        var decorator = new AdornerDecorator { Child = target };
        var expression = Bind(target, TextBox.TextProperty);
        Invalid(expression);
        var original = decorator.AdornerLayer.GetAdorners(target)[0];
        decorator.Child = null;
        Validation.ClearInvalid(expression);
        await Assert.That(Validation.GetHasError(target)).IsFalse();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)[0]).IsSameReferenceAs(original);
    }

    /// <summary>Feedback follows effective target visibility while retaining its adorner identity.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayerUpdateSynchronizesFeedbackVisibility()
    {
        var target = new Border();
        var decorator = new AdornerDecorator { Child = target };
        SetConnected(decorator, true);
        try
        {
            Invalid(Bind(target, FrameworkElement.TagProperty));
            var layer = decorator.AdornerLayer;
            var adorner = layer.GetAdorners(target)[0];
            Size layoutSize = new(LayoutWidth, LayoutHeight);
            decorator.Measure(layoutSize);
            decorator.Arrange(new(layoutSize));
            await Assert.That(adorner.Visibility).IsEqualTo(Visibility.Visible);

            target.Visibility = Visibility.Hidden;
            decorator.Measure(layoutSize);
            decorator.Arrange(new(layoutSize));
            layer.Update();
            layer.Arrange(new(layoutSize));
            await Assert.That(adorner.Visibility).IsEqualTo(Visibility.Collapsed);

            target.Visibility = Visibility.Visible;
            decorator.Measure(layoutSize);
            decorator.Arrange(new(layoutSize));
            layer.Update();
            layer.Arrange(new(layoutSize));
            await Assert.That(adorner.Visibility).IsEqualTo(Visibility.Visible);
            await Assert.That(layer.GetAdorners(target)[0]).IsSameReferenceAs(adorner);
        }
        finally
        {
            SetConnected(decorator, false);
        }
    }

    /// <summary>Disconnected feedback collapses during the first layer update.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisconnectedTargetFeedbackCollapsesAtLayerUpdate()
    {
        var target = new Border();
        var decorator = new AdornerDecorator { Child = target };
        Invalid(Bind(target, FrameworkElement.TagProperty));
        Size layoutSize = new(LayoutWidth, LayoutHeight);
        decorator.Measure(layoutSize);
        decorator.Arrange(new(layoutSize));
        await Assert.That(target.IsVisible).IsFalse();
        await Assert.That(decorator.AdornerLayer.GetAdorners(target)[0].Visibility).IsEqualTo(Visibility.Collapsed);
    }

    /// <summary>Changes the existing internal presentation-root connection without a native window.</summary>
    /// <param name="element">The root element.</param>
    /// <param name="connected">The presentation connection state.</param>
    private static void SetConnected(FrameworkElement element, bool connected)
    {
        var method = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The presentation connection seam is missing.");
        _ = method.Invoke(element, [connected]);
    }

    /// <summary>Creates a binding that raises validation notifications.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="property">The target property.</param>
    /// <returns>The attached expression.</returns>
    private static BindingExpressionBase Bind(FrameworkElement target, DependencyProperty property) =>
        target.SetBinding(property, new Binding { Source = "value", NotifyOnValidationError = true });

    /// <summary>Publishes one explicit validation error.</summary>
    /// <param name="expression">The expression to invalidate.</param>
    private static void Invalid(BindingExpressionBase expression)
    {
        ValidationError error = new(new ExceptionValidationRule(), expression);
        Validation.MarkInvalid(expression, error);
    }
}
