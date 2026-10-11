// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Navigation;

/// <summary>Connects a <see cref="NavigationService"/> to the element that presents its content.</summary>
internal interface INavigatorHost
{
    /// <summary>Gets the element that hosts the navigation.</summary>
    DependencyObject Element { get; }

    /// <summary>Gets the navigation service.</summary>
    NavigationService Service { get; }

    /// <summary>Gets the journal in use, or null when the navigator does not keep history.</summary>
    NavigationJournal? Journal { get; }

    /// <summary>Gets a value indicating whether the navigator owns its journal.</summary>
    bool OwnsJournal { get; }

    /// <summary>Gets the base URI used to resolve relative navigation targets.</summary>
    Uri? BaseUri { get; }

    /// <summary>Presents navigated content without starting another navigation.</summary>
    /// <param name="content">The content.</param>
    void PresentContent(object? content);

    /// <summary>Notifies the host that the navigation source changed.</summary>
    /// <param name="source">The new source.</param>
    void OnSourceChanged(Uri? source);
}
