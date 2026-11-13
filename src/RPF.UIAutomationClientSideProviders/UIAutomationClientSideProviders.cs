// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation;

namespace UIAutomationClientsideProviders;

/// <summary>Lists the client-side providers that wrap controls without native automation support.</summary>
public static class UIAutomationClientSideProviders
{
    /// <summary>The client-side provider descriptions. The table is empty because no Win32 control proxies exist on a portable platform.</summary>
    [SuppressMessage("Design", "SST1499", Justification = "WPF declares this table as a public mutable static field.")]
    [SuppressMessage("Design", "SST1401", Justification = "WPF declares this table as a public static field.")]
    public static ClientSideProviderDescription[] ClientSideProviderDescriptionTable = [];
}
