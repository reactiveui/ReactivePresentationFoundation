// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

/// <summary>Exception classification required by the linked converter.</summary>
internal static class BindingExpression
{
    /// <summary>Tests whether the exception is critical.</summary>
    /// <param name="exception">The exception.</param>
    /// <returns>Whether the exception is critical.</returns>
    internal static bool IsCriticalException(Exception exception) => exception is OutOfMemoryException or StackOverflowException or AccessViolationException;
}
