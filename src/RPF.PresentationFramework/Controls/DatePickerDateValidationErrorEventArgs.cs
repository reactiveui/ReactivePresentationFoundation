// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort DatePickerDateValidationErrorParityV1259); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Provides data for a date validation error event.</summary>
public class DatePickerDateValidationErrorEventArgs : EventArgs
{
    /// <summary>The exception that triggered the validation error.</summary>
    private Exception _exception;

    /// <summary>The text being parsed.</summary>
    private string _text;

    /// <summary>Whether the original exception should be thrown.</summary>
    private bool _throwException;

    /// <summary>Initializes a new instance of the <see cref="DatePickerDateValidationErrorEventArgs"/> class.</summary>
    /// <param name="exception">The exception that triggered the validation error.</param>
    /// <param name="text">The text being parsed.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the canonical constructor and payload accessor implementation.")]
    public DatePickerDateValidationErrorEventArgs(Exception exception, string text)
    {
        Text = text;
        Exception = exception;
    }

    /// <summary>Gets the exception that triggered the validation error.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical public getter without CompilerGeneratedAttribute.")]
    public Exception Exception
    {
        get => _exception;
        private set => _exception = value;
    }

    /// <summary>Gets the text being parsed.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical public getter without CompilerGeneratedAttribute.")]
    public string Text
    {
        get => _text;
        private set => _text = value;
    }

    /// <summary>Gets or sets a value indicating whether the exception should be thrown.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessors without CompilerGeneratedAttribute.")]
    public bool ThrowException
    {
        get => _throwException;
        set => _throwException = value;
    }
}

#nullable restore annotations
