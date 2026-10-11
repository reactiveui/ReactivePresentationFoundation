// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Identifies how the navigation service turns the content of a destination into an object, as <c>MimeObjectFactory</c> does in WPF.</summary>
internal enum NavigationContentKind
{
    /// <summary>The content has no converter.</summary>
    Unknown,

    /// <summary>XAML markup, read with <c>XamlReader</c>.</summary>
    Xaml,

    /// <summary>Compiled XAML, read through the registered root loader.</summary>
    Baml,

    /// <summary>HTML or another web document, hosted in a <see cref="Controls.WebBrowser"/>.</summary>
    Html,
}
