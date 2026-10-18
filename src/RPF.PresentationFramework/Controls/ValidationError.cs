// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Describes one failed binding validation.</summary>
public class ValidationError
{
    /// <summary>Initializes a new instance of the <see cref="ValidationError"/> class.</summary>
    /// <param name="ruleInError">The rule that rejected the value.</param>
    /// <param name="bindingInError">The binding expression that owns the failure.</param>
    public ValidationError(ValidationRule ruleInError, object bindingInError)
        : this(ruleInError, bindingInError, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ValidationError"/> class.</summary>
    /// <param name="ruleInError">The rule that rejected the value.</param>
    /// <param name="bindingInError">The binding expression that owns the failure.</param>
    /// <param name="errorContent">The application-facing error content.</param>
    /// <param name="exception">The exception captured during source update.</param>
    public ValidationError(ValidationRule ruleInError, object bindingInError, object? errorContent, Exception? exception)
    {
        ArgumentNullException.ThrowIfNull(ruleInError);
        ArgumentNullException.ThrowIfNull(bindingInError);
        RuleInError = ruleInError;
        BindingInError = bindingInError;
        ErrorContent = errorContent;
        Exception = exception;
    }

    /// <summary>Gets or sets the rule that rejected the value.</summary>
    public ValidationRule RuleInError { get; set; }

    /// <summary>Gets the binding expression that owns the failure.</summary>
    public object BindingInError { get; }

    /// <summary>Gets or sets the application-facing error content.</summary>
    public object? ErrorContent { get; set; }

    /// <summary>Gets or sets the exception captured during source update.</summary>
    public Exception? Exception { get; set; }
}
