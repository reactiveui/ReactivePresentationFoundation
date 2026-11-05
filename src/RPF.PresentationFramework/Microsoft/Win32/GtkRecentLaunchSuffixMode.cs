// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace Microsoft.Win32;

/// <summary>Determines when the recent-item argument is resolved.</summary>
internal enum GtkRecentLaunchSuffixMode
{
    /// <summary>Preserve the supplied value as a literal argument.</summary>
    Literal,

    /// <summary>Let GTK expand the supplied field code when the bookmark is read.</summary>
    BookmarkPlaceholder,

    /// <summary>Let GIO expand the supplied field code when a file is supplied to launch.</summary>
    DeferredPlaceholder,
}
