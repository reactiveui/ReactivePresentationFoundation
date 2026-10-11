// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;

namespace RPF.Presentation;

/// <summary>
/// Creates the root object of a compiled (BAML) resource. This RPF extension lets the framework load a compiled application resource
/// that WPF loads with <c>XamlReader.LoadBaml</c>, for example the page that a <c>PageContent.Source</c> names with a
/// <c>pack://application:,,,/Assembly;component/Page.xaml</c> URI. A loader that implements it is installed through
/// <see cref="PresentationRuntime.ComponentLoader"/>; <c>RPF.Baml.BamlComponentLoader</c> does.
/// </summary>
public interface ICompiledRootLoader
{
    /// <summary>Creates the root object of a compiled resource and fills it from the resource.</summary>
    /// <param name="stream">The compiled resource. The loader does not close it.</param>
    /// <param name="baseUri">The URI of the resource, which becomes the base URI of the root.</param>
    /// <param name="resourceAssembly">The assembly that holds the resource, in which the types of the local namespaces are looked up.</param>
    /// <returns>The root object.</returns>
    [RequiresUnreferencedCode("Compiled markup names types, members and converters by string, so the application must keep what the markup uses.")]
    object LoadRoot(Stream stream, Uri baseUri, Assembly? resourceAssembly);
}
