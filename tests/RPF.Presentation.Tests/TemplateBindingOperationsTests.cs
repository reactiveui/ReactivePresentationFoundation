// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks public binding operations distinguish TemplateBinding from ordinary template bindings.</summary>
public sealed class TemplateBindingOperationsTests
{
    /// <summary>The initial template source value.</summary>
    private const string TemplateText = "template";

    /// <summary>The replacement local source value.</summary>
    private const string LocalText = "local";

    /// <summary>The changed template source value.</summary>
    private const string UpdatedText = "updated";

    /// <summary>The locally bound opacity.</summary>
    private const double BoundOpacity = 0.5;

    /// <summary>Checks the target guard runs before the dependency-property guard.</summary>
    /// <param name="nullProperty">Whether both arguments are null.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearBindingValidatesTargetFirst(bool nullProperty) =>
        await Assert.That(GetNullParameter(() => BindingOperations.ClearBinding(null!, nullProperty ? null! : TextBlock.TextProperty))).IsEqualTo("target");

    /// <summary>Checks both target kinds report the public dependency-property parameter name.</summary>
    /// <param name="nonvisual">Whether the target uses raw local expression storage.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearBindingValidatesProperty(bool nonvisual)
    {
        DependencyObject target = nonvisual ? new DependencyObject() : new TextBlock();
        await Assert.That(GetNullParameter(() => BindingOperations.ClearBinding(target, null!))).IsEqualTo("dp");
    }

    /// <summary>Checks genuine template expressions retain their value without appearing as data bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplateBindingIsAbsentFromEveryBindingQuery()
    {
        var target = new TextBlock();
        _ = target.SetTemplateBinding(TextBlock.TextProperty, new Binding { Source = TemplateText }, true);

        await Assert.That(target.Text).IsEqualTo(TemplateText);
        await Assert.That(target.GetBindingExpression(TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetBindingBase(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetBinding(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetMultiBinding(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetMultiBindingExpression(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetPriorityBinding(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.GetPriorityBindingExpression(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.IsDataBound(target, TextBlock.TextProperty)).IsFalse();
    }

    /// <summary>Checks normal bindings remain queryable at either local or template precedence.</summary>
    /// <param name="template">Whether to install an ordinary binding at template precedence.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrdinaryBindingRemainsVisible(bool template)
    {
        var target = new TextBlock();
        var binding = new Binding { Source = "bound" };
        var expression = template ? target.SetTemplateBinding(TextBlock.TextProperty, binding, false) : target.SetBinding(TextBlock.TextProperty, binding);

        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsSameReferenceAs(expression);
        await Assert.That(BindingOperations.GetBindingExpression(target, TextBlock.TextProperty)).IsSameReferenceAs(expression);
        await Assert.That(BindingOperations.GetBindingBase(target, TextBlock.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(BindingOperations.GetBinding(target, TextBlock.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(BindingOperations.IsDataBound(target, TextBlock.TextProperty)).IsTrue();
        await Assert.That(target.Text).IsEqualTo("bound");
    }

    /// <summary>Checks clearing a binding only clears local values and keeps either template expression alive.</summary>
    /// <param name="templateBinding">Whether the template expression represents TemplateBinding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearBindingPreservesTemplateExpression(bool templateBinding)
    {
        var source = new TextBlock { Text = TemplateText };
        var target = new TextBlock();
        var expression = target.SetTemplateBinding(TextBlock.TextProperty, new(nameof(TextBlock.Text)) { Source = source }, templateBinding);
        target.Text = LocalText;

        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsNull();
        await Assert.That(BindingOperations.IsDataBound(target, TextBlock.TextProperty)).IsFalse();
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);

        await Assert.That(target.Text).IsEqualTo(LocalText);
        target.ClearValue(TextBlock.TextProperty);
        source.Text = UpdatedText;
        await Assert.That(target.Text).IsEqualTo(UpdatedText);
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsSameReferenceAs(templateBinding ? null : expression);
    }

    /// <summary>Checks a visible template expression survives an individual clear and remains live.</summary>
    /// <param name="templateBinding">Whether the template expression represents TemplateBinding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearBindingPreservesVisibleTemplateExpression(bool templateBinding)
    {
        var source = new TextBlock { Text = TemplateText };
        var target = new TextBlock();
        var expression = target.SetTemplateBinding(TextBlock.TextProperty, new(nameof(TextBlock.Text)) { Source = source }, templateBinding);

        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        source.Text = UpdatedText;

        await Assert.That(target.Text).IsEqualTo(UpdatedText);
        await Assert.That(BindingOperations.IsDataBound(target, TextBlock.TextProperty)).IsEqualTo(!templateBinding);
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsSameReferenceAs(templateBinding ? null : expression);
        await Assert.That(target.ReadLocalValue(TextBlock.TextProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Checks bulk clearing retires local bindings while preserving template expressions and literal values.</summary>
    /// <param name="templateBinding">Whether the template expression represents TemplateBinding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearAllBindingsPreservesTemplateAndLiteralValues(bool templateBinding)
    {
        var source = new TextBlock { Text = TemplateText };
        var target = new TextBlock();
        _ = target.SetTemplateBinding(TextBlock.TextProperty, new(nameof(TextBlock.Text)) { Source = source }, templateBinding);
        target.Text = "literal";
        _ = target.SetBinding(UIElement.OpacityProperty, new Binding { Source = BoundOpacity });

        BindingOperations.ClearAllBindings(target);

        await Assert.That(target.Text).IsEqualTo("literal");
        await Assert.That(target.Opacity).IsEqualTo(1.0);
        await Assert.That(BindingOperations.IsDataBound(target, UIElement.OpacityProperty)).IsFalse();
        target.ClearValue(TextBlock.TextProperty);
        source.Text = UpdatedText;
        await Assert.That(target.Text).IsEqualTo(UpdatedText);
        await Assert.That(BindingOperations.IsDataBound(target, TextBlock.TextProperty)).IsEqualTo(!templateBinding);
    }

    /// <summary>Checks replacing a genuine template expression with a local binding restores ordinary queries.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LocalBindingReplacementIsVisibleAndCanBeCleared()
    {
        var target = new TextBlock();
        _ = target.SetTemplateBinding(TextBlock.TextProperty, new Binding { Source = TemplateText }, true);
        var binding = new Binding { Source = LocalText };
        var expression = target.SetBinding(TextBlock.TextProperty, binding);

        await Assert.That(BindingOperations.GetBinding(target, TextBlock.TextProperty)).IsSameReferenceAs(binding);
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsSameReferenceAs(expression);
        await Assert.That(target.Text).IsEqualTo(LocalText);
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        await Assert.That(BindingOperations.IsDataBound(target, TextBlock.TextProperty)).IsFalse();
        await Assert.That(target.Text).IsEqualTo(TemplateText);
    }

    /// <summary>Reads an actual null guard's public parameter name.</summary>
    /// <param name="operation">The public operation under test.</param>
    /// <returns>The observed parameter name, or null if no guard ran.</returns>
    private static string? GetNullParameter(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (ArgumentNullException exception)
        {
            return exception.ParamName;
        }
    }
}
