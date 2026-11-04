// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>The resolved startup directory and ordered available shortcuts.</summary>
/// <param name="InitialDirectory">The selected initial hint, if any.</param>
/// <param name="Places">The ordered available shortcut paths.</param>
internal sealed record FolderDialogPreflightResult(string? InitialDirectory, string[] Places);
