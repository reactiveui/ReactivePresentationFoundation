// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Handles a notification of a BAML localization error.</summary>
/// <param name="sender">The source of the notification.</param>
/// <param name="e">The resource key and localization error.</param>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711", Justification = "The delegate name matches the canonical WPF public API.")]
public delegate void BamlLocalizerErrorNotifyEventHandler(object sender, BamlLocalizerErrorNotifyEventArgs e);

#nullable restore annotations
