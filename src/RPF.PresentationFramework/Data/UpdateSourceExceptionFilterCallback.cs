// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Represents a callback that examines an exception encountered while updating a binding source.</summary>
/// <param name="bindExpression">The binding expression associated with the source update.</param>
/// <param name="exception">The exception encountered during the source update.</param>
/// <returns>The object returned by the application's exception filter.</returns>
public delegate object UpdateSourceExceptionFilterCallback(object bindExpression, Exception exception);
