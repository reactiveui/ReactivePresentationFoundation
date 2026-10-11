// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/FrameworkElement.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using MS.Internal;

namespace System.Windows;

/// <summary>Takes part in the synchronized input of automation clients on behalf of the templated parent.</summary>
public partial class FrameworkElement
{
    /// <summary>Adds the synchronized input handler of the templated parent, which listens for the input that an element of its template handles.</summary>
    /// <param name="route">The route that collects the handlers of this element.</param>
    /// <param name="routedEvent">The routed event.</param>
    internal override void AddSynchronizedInputPreOpportunityHandlerCore(SynchronizedInputRoute route, RoutedEvent? routedEvent) =>
        (RawTemplatedParent as UIElement)?.AddSynchronizedInputPreOpportunityHandler(route, routedEvent);
}
