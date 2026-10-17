// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Creates object writers sharing a parent writer's schema context.</summary>
public interface IXamlObjectWriterFactory
{
    /// <summary>Creates an object writer with the supplied settings.</summary>
    /// <param name="settings">The child writer settings.</param>
    /// <returns>The new object writer.</returns>
    XamlObjectWriter GetXamlObjectWriter(XamlObjectWriterSettings settings);

    /// <summary>Returns a copy of the parent writer settings.</summary>
    /// <returns>The parent's settings.</returns>
    XamlObjectWriterSettings GetParentSettings();
}
