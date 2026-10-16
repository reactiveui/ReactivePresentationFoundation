// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.ComponentModel;

/// <summary>Handles an impending current-item change.</summary>
/// <param name="sender">The object publishing the change.</param>
/// <param name="e">The cancellation state for the change.</param>
#nullable disable annotations
[SuppressMessage("Naming", "CA1711", Justification = "Retains the canonical WPF delegate name.")]
public delegate void CurrentChangingEventHandler(object sender, CurrentChangingEventArgs e);
#nullable restore annotations
