// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>The exception thrown when an automation client acts on an element that is no longer available.</summary>
public class ElementNotAvailableException : InvalidOperationException
{
    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    public ElementNotAvailableException()
        : base("The element is not available.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public ElementNotAvailableException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ElementNotAvailableException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused this one.</param>
    public ElementNotAvailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
