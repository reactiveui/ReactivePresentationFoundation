// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Composes optional filesystem and persistent-state operations for file startup.</summary>
internal sealed class GtkFileInitialSelectionOperations
{
    /// <summary>Gets the optional directory hint resolver.</summary>
    internal Func<string, string?>? ResolveDirectory { get; init; }

    /// <summary>Gets the optional cancellation-aware persistent-state reader.</summary>
    internal Func<Guid, Func<bool>, string?>? ReadRemembered { get; init; }

    /// <summary>Gets the optional cancellation-aware file-name resolver.</summary>
    internal Func<string, string?, Func<bool>, string?>? ResolveEntry { get; init; }

    /// <summary>Gets the optional directory existence reader.</summary>
    internal Func<string, bool>? DirectoryExists { get; init; }
}
