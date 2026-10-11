// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Connects framework content elements to the shared keyboard-navigation service.</summary>
public partial class FrameworkContentElement
{
    /// <inheritdoc/>
    public sealed override bool MoveFocus(TraversalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return KeyboardNavigation.Navigate(this, request);
    }

    /// <inheritdoc/>
    public sealed override DependencyObject? PredictFocus(FocusNavigationDirection direction) =>
        KeyboardNavigation.Predict(this, direction);
}
