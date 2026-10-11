// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>The writer settings contract used by the generator fixture.</summary>
public sealed class XamlObjectWriterSettings
{
    /// <summary>Gets or sets the writer root.</summary>
    public object? RootObjectInstance { get; set; }
}
