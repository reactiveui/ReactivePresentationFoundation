// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Groups application acceptance with the lifetime of its deferred native response.</summary>
/// <param name="AcceptResponse">Validates a response while its native signal remains connected.</param>
/// <param name="ResponsePending">Checks whether asynchronous native validation remains pending.</param>
internal sealed record GtkDialogAcceptance(Func<int, bool> AcceptResponse, Func<bool>? ResponsePending);
