// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable disable annotations

/// <summary>Represents the method that handles a data object setting-data event.</summary>
/// <param name="sender">The event sender.</param>
/// <param name="e">The event data.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "Preserves the canonical public WPF DataObjectSettingDataEventHandler delegate name.")]
public delegate void DataObjectSettingDataEventHandler(object sender, DataObjectSettingDataEventArgs e);
