// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Threading;

/// <summary>Controls whether a dispatcher callback exception enters the handling route.</summary>
/// <param name="sender">The publishing dispatcher.</param>
/// <param name="e">The exception and catch decision.</param>
[SuppressMessage(
    "Naming",
    "CA1711",
    Justification = "Verified WPF public metadata declares this exact delegate name; renaming it changes the compatibility contract.")]
public delegate void DispatcherUnhandledExceptionFilterEventHandler(object sender, DispatcherUnhandledExceptionFilterEventArgs e);
