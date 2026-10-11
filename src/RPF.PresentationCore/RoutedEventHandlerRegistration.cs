// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Retains one original invocation, its adapter and handled-event eligibility.</summary>
/// <param name="Handler">The invocation adapter.</param>
/// <param name="HandledEventsToo">Whether handled events are included.</param>
/// <param name="OriginalHandler">The original invocation-list entry.</param>
internal sealed record RoutedEventHandlerRegistration(EventHandler<RoutedEventArgs> Handler, bool HandledEventsToo, Delegate OriginalHandler);
