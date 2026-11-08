// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Minimal source-linked fixture contract for handler binding.</summary>
public sealed class XamlSetMarkupExtensionEventArgs : EventArgs
{
    /// <summary>Gets or sets whether the handler ran.</summary>
    public bool Handled { get; set; }
}
