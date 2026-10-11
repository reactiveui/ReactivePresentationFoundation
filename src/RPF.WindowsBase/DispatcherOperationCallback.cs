// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Invokes a dispatcher callback with one argument and returns its result.</summary>
/// <param name="arg">The callback argument.</param>
/// <returns>The callback result.</returns>
#nullable disable annotations
public delegate object DispatcherOperationCallback(object arg);
#nullable restore annotations
