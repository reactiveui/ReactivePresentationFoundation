// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Xaml.Compiler;

/// <summary>Retains a page's physical diagnostic path separately from its logical application resource path.</summary>
/// <param name="File">The absolute physical source path.</param>
/// <param name="LogicalPath">The project-relative or linked resource path.</param>
/// <param name="Root">The parsed XML root with original source locations.</param>
internal sealed record CompilerPage(string File, string LogicalPath, XamlElement Root);
