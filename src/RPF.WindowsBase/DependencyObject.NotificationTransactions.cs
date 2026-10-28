// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Composes physical operations with typed reactive notification lifetimes.</summary>
public partial class DependencyObject
{
    /// <summary>Defers typed notifications without resolving a deferred effective or local value.</summary>
    /// <param name="property">The exact dependency property identity.</param>
    /// <returns>The notification transaction.</returns>
    internal IDisposable BeginPropertyNotificationTransaction(DependencyProperty property) =>
        GetPropertyStore().BeginNotificationTransaction(property.Storage);

    /// <summary>Publishes a physical operation independently of a surrounding typed notification transaction.</summary>
    /// <param name="property">The exact dependency property identity.</param>
    /// <returns>A lexical scope restoring the surrounding transaction after nested operations complete.</returns>
    internal IDisposable SuspendPropertyNotificationTransaction(DependencyProperty property) =>
        GetPropertyStore().SuspendNotificationTransaction(property.Storage);

    /// <summary>Abandons the pending typed transition of an interrupted physical operation.</summary>
    /// <param name="property">The exact dependency property identity.</param>
    internal void DiscardPendingPropertyNotificationTransaction(DependencyProperty property) =>
        GetPropertyStore().DiscardPendingNotificationTransaction(property.Storage);
}
