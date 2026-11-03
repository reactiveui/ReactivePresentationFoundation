// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Annotations.Storage;

/// <summary>Represents the method that handles a change to the content of an annotation store.</summary>
/// <param name="sender">The annotation store.</param>
/// <param name="e">The details of the change.</param>
[SuppressMessage("Naming", "CA1711", Justification = "WPF 10.0.13 names this delegate type, so the public contract keeps the name.")]
public delegate void StoreContentChangedEventHandler(object sender, StoreContentChangedEventArgs e);
