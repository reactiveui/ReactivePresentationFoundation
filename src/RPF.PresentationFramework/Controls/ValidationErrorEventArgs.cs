// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Reports an addition to or removal from an element's validation errors.</summary>
public class ValidationErrorEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ValidationErrorEventArgs"/> class.</summary>
    /// <param name="error">The affected validation error.</param>
    /// <param name="action">Whether the error was added or removed.</param>
    internal ValidationErrorEventArgs(ValidationError error, ValidationErrorEventAction action)
        : base(Validation.ErrorEvent)
    {
        Error = error;
        Action = action;
    }

    /// <summary>Gets the affected validation error.</summary>
    public ValidationError Error { get; }

    /// <summary>Gets whether the error was added or removed.</summary>
    public ValidationErrorEventAction Action { get; }

    /// <inheritdoc/>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        var handler = (EventHandler<ValidationErrorEventArgs>)genericHandler;
        handler(genericTarget, this);
    }
}
