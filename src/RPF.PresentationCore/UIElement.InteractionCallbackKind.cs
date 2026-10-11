// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Defines the interaction cleanup phases used by this input element.</summary>
public partial class UIElement
{
    /// <summary>Selects an interaction cleanup phase without allocating a callback delegate.</summary>
    private enum InteractionCallbackKind
    {
        /// <summary>Invalidates measurement and arrangement.</summary>
        Measure,

        /// <summary>Invalidates presentation without changing layout.</summary>
        Visual,

        /// <summary>Cancels pointer gestures immediately.</summary>
        Cancellation,

        /// <summary>Cancels gestures and clears focus removed with a subtree.</summary>
        DetachCancellation,
    }
}
