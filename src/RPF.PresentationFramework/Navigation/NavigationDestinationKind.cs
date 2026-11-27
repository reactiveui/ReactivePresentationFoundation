// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Identifies where a navigation destination is read from.</summary>
internal enum NavigationDestinationKind
{
    /// <summary>A resource or content file of the application, named by a <c>pack://application:,,,/</c> URI.</summary>
    Application,

    /// <summary>A file beside the application, named by a <c>pack://siteoforigin:,,,/</c> URI.</summary>
    SiteOfOrigin,

    /// <summary>A file, named by a <c>file:</c> URI.</summary>
    File,

    /// <summary>A remote document, named by an <c>http:</c> or <c>https:</c> URI.</summary>
    Web,

    /// <summary>A destination whose scheme the navigation service does not read.</summary>
    Unsupported,
}
