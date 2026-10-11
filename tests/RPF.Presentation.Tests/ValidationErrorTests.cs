// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical validation-error construction, mutable state and binding ownership.</summary>
public sealed class ValidationErrorTests
{
    /// <summary>The short constructor retains arbitrary non-null ownership and defaults optional state to null.</summary>
    [Test]
    public void ShortConstructorRetainsRuleAndOwner()
    {
        var rule = new ExceptionValidationRule();
        object owner = new();
        var error = new ValidationError(rule, owner);
        Require(ReferenceEquals(error.RuleInError, rule), "Rule identity changed.");
        Require(ReferenceEquals(error.BindingInError, owner), "An arbitrary owner must be retained by identity.");
        Require(error.ErrorContent is null && error.Exception is null, "Optional state must default to null.");
    }

    /// <summary>The full constructor retains original references for every optional null combination.</summary>
    [Test]
    public void FullConstructorRetainsAllOptionalCombinations()
    {
        var rule = new ExceptionValidationRule();
        object owner = new();
        object content = new();
        var exception = new InvalidOperationException("validation failure");
        CheckState(new(rule, owner, content, exception), rule, owner, content, exception);
        CheckState(new(rule, owner, null!, exception), rule, owner, null, exception);
        CheckState(new(rule, owner, content, null!), rule, owner, content, null);
        CheckState(new(rule, owner, null!, null!), rule, owner, null, null);
    }

    /// <summary>Both constructors reject absent required arguments and report the first invalid parameter.</summary>
    [Test]
    public void ConstructorsRejectNullRequiredArgumentsInCanonicalOrder()
    {
        const string ruleParameterName = "ruleInError";
        var rule = new ExceptionValidationRule();
        object owner = new();
        RequireNullArgument(() => _ = new ValidationError(null!, owner), ruleParameterName);
        RequireNullArgument(() => _ = new ValidationError(rule, null!), "bindingInError");
        RequireNullArgument(static () => _ = new ValidationError(null!, null!), ruleParameterName);
        RequireNullArgument(() => _ = new ValidationError(null!, owner, null!, null!), ruleParameterName);
        RequireNullArgument(() => _ = new ValidationError(rule, null!, null!, null!), "bindingInError");
        RequireNullArgument(static () => _ = new ValidationError(null!, null!, null!, null!), ruleParameterName);
    }

    /// <summary>Mutable properties accept replacements and null without changing the original binding owner.</summary>
    [Test]
    public void MutablePropertiesRetainReferencesAndAllowNull()
    {
        var initialRule = new ExceptionValidationRule();
        var replacementRule = new DataErrorValidationRule();
        object owner = new();
        object content = new();
        var exception = new InvalidOperationException("replacement failure");
        var error = new ValidationError(initialRule, owner);
        error.RuleInError = replacementRule;
        error.ErrorContent = content;
        error.Exception = exception;
        CheckState(error, replacementRule, owner, content, exception);
        error.RuleInError = null!;
        error.ErrorContent = null!;
        error.Exception = null!;
        CheckState(error, null, owner, null, null);
        error.RuleInError = initialRule;
        error.ErrorContent = content;
        error.Exception = exception;
        CheckState(error, initialRule, owner, content, exception);
    }

    /// <summary>The genuine public subclassing surface preserves normal construction and inherited mutability.</summary>
    [Test]
    public void SubclassInheritsConstructionAndMutableState()
    {
        var rule = new ExceptionValidationRule();
        object owner = new();
        ValidationError error = new DerivedError(rule, owner);
        object content = new();
        error.ErrorContent = content;
        CheckState(error, rule, owner, content, null);
    }

    /// <summary>Manual binding validation publishes the original error and observes its mutable content.</summary>
    [Test]
    public void ManualBindingValidationRetainsMutableError()
    {
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding { Source = "value" });
        var rule = new ExceptionValidationRule();
        var error = new ValidationError(rule, expression);
        Validation.MarkInvalid(expression, error);
        Require(ReferenceEquals(expression.ValidationError, error), "Expression must retain the manually supplied error.");
        Require(ReferenceEquals(Validation.GetErrors(target)[0], error), "Attached errors must retain the same error.");
        object content = new();
        error.ErrorContent = content;
        Require(ReferenceEquals(expression.ValidationError!.ErrorContent, content), "The expression must observe mutable content.");
        Require(ReferenceEquals(Validation.GetErrors(target)[0].ErrorContent, content), "Attached errors must observe mutable content.");
        Require(ReferenceEquals(error.BindingInError, expression), "Manual validation must preserve its original owner.");
        Validation.ClearInvalid(expression);
        Require(expression.ValidationError is null && !Validation.GetHasError(target), "Clearing manual validation must remove the error.");
    }

    /// <summary>Checks one independently specified set of retained references.</summary>
    /// <param name="error">The constructed or mutated error.</param>
    /// <param name="rule">The expected rule.</param>
    /// <param name="owner">The expected original owner.</param>
    /// <param name="content">The expected content.</param>
    /// <param name="exception">The expected exception.</param>
    private static void CheckState(ValidationError error, ValidationRule? rule, object owner, object? content, Exception? exception)
    {
        Require(ReferenceEquals(error.RuleInError, rule), "Rule identity changed.");
        Require(ReferenceEquals(error.BindingInError, owner), "Owner identity changed.");
        Require(ReferenceEquals(error.ErrorContent, content), "Content identity changed.");
        Require(ReferenceEquals(error.Exception, exception), "Exception identity changed.");
    }

    /// <summary>Requires the canonical exception type and parameter name for invalid construction.</summary>
    /// <param name="construct">The invalid constructor invocation.</param>
    /// <param name="parameterName">The expected rejected parameter.</param>
    private static void RequireNullArgument(Action construct, string parameterName)
    {
        try
        {
            construct();
        }
        catch (ArgumentNullException exception)
        {
            Require(exception.ParamName == parameterName, "Constructor rejected the wrong parameter.");
            return;
        }

        throw new InvalidOperationException("Constructor accepted a null required argument.");
    }

    /// <summary>Requires an independently specified observable result.</summary>
    /// <param name="condition">The condition to require.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Exercises the genuine public subclassing surface.</summary>
    private sealed class DerivedError : ValidationError
    {
        /// <summary>Initializes a new instance of the <see cref="DerivedError"/> class.</summary>
        /// <param name="rule">The validation rule.</param>
        /// <param name="owner">The arbitrary binding owner.</param>
        internal DerivedError(ValidationRule rule, object owner)
            : base(rule, owner)
        {
        }
    }
}
