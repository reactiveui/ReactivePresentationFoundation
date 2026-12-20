// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>The built-in templates a <see cref="ContentPresenter"/> chooses when no data template applies, as in WPF.</summary>
internal enum BuiltInContentKind
{
    /// <summary>No built-in template: a data template, or nothing.</summary>
    None,

    /// <summary>The content is an element and is the visual child itself.</summary>
    Element,

    /// <summary>The content is a string shown by a text block.</summary>
    String,

    /// <summary>The content is a string with an access key marker shown by access text.</summary>
    AccessText,

    /// <summary>The content is other data shown as text.</summary>
    Default,
}
