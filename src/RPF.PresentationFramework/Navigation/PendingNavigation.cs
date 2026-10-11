// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;

namespace System.Windows.Navigation;

/// <summary>A navigation to a destination whose content is being loaded: the parameters that the navigation completes with.</summary>
/// <param name="Target">The resolved destination.</param>
/// <param name="Shown">The URI that events and the journal show.</param>
/// <param name="Request">The web request that fetches the destination, or null for a local destination.</param>
/// <param name="ExtraData">The application data.</param>
/// <param name="Mode">The navigation mode.</param>
/// <param name="JournalTarget">The journal entry being navigated to, or null.</param>
/// <param name="StateToSave">The state to save for the leaving content.</param>
internal sealed record PendingNavigation(
    NavigationDestination Target,
    Uri Shown,
    WebRequest? Request,
    object? ExtraData,
    NavigationMode Mode,
    JournalEntry? JournalTarget,
    CustomContentState? StateToSave);
