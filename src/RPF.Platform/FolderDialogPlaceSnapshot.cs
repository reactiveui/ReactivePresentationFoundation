// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.ExceptionServices;

namespace RPF.Platform;

/// <summary>A detached shortcut or a failure deferred to its original iteration position.</summary>
/// <param name="KnownFolder">The known-folder identifier.</param>
/// <param name="Path">The supplied path.</param>
/// <param name="Error">The deferred capture failure.</param>
internal readonly record struct FolderDialogPlaceSnapshot(Guid KnownFolder, string? Path, ExceptionDispatchInfo? Error);
