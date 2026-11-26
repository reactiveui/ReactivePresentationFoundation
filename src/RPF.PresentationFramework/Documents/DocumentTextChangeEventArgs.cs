// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Carries a document event's own immutable change spans through reentrant handlers.</summary>
/// <param name="changes">The changed spans.</param>
internal sealed class DocumentTextChangeEventArgs(TextChange[] changes) : EventArgs
{
    /// <summary>Gets the changed spans for this notification.</summary>
    internal TextChange[] Changes { get; } = changes;
}
