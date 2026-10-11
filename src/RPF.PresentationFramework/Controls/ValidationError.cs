// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13, commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls;

#nullable disable

/// <summary>Describes one failed binding validation.</summary>
public class ValidationError
{
    /// <summary>The binding expression that owns the failure.</summary>
    private readonly object _bindingInError;

    /// <summary>The rule that rejected the value.</summary>
    private ValidationRule _ruleInError;

    /// <summary>The application-facing error content.</summary>
    private object _errorContent;

    /// <summary>The exception captured during source update.</summary>
    private Exception _exception;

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
    [SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and explicit property accessors.")]
    public ValidationError(ValidationRule ruleInError, object bindingInError, object errorContent, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(ruleInError);
        ArgumentNullException.ThrowIfNull(bindingInError);
        _ruleInError = ruleInError;
        _bindingInError = bindingInError;
        _errorContent = errorContent;
        _exception = exception;
    }

    /// <summary>Gets or sets the rule that rejected the value.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF accessors have no CompilerGeneratedAttribute.")]
    public ValidationRule RuleInError
    {
        get => _ruleInError;
        set => _ruleInError = value;
    }

    /// <summary>Gets the binding expression that owns the failure.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF getter has no CompilerGeneratedAttribute.")]
    public object BindingInError => _bindingInError;

    /// <summary>Gets or sets the application-facing error content.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF accessors have no CompilerGeneratedAttribute.")]
    public object ErrorContent
    {
        get => _errorContent;
        set => _errorContent = value;
    }

    /// <summary>Gets or sets the exception captured during source update.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Canonical WPF accessors have no CompilerGeneratedAttribute.")]
    public Exception Exception
    {
        get => _exception;
        set => _exception = value;
    }
}

#nullable restore
