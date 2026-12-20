// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Keeps the reusable dependency property change records of the dispatcher's thread.</summary>
public sealed partial class Dispatcher
{
    /// <summary>
    /// Gets or sets the records that dependency objects of this dispatcher reuse across property changes. Only the dispatcher's
    /// thread reads or writes it, and the property system owns its type.
    /// </summary>
    internal object? PropertyChangeRecords { get; set; }
}
