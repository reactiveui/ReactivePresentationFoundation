// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>The access key entry point of <see cref="UIElement"/>.</summary>
public partial class UIElement
{
    /// <summary>Invokes the access key handling of this element for the access key manager.</summary>
    /// <param name="e">The access-key event.</param>
    internal void InvokeAccessKey(Input.AccessKeyEventArgs e) => OnAccessKey(e);
}
