// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Supplies the base URI used to resolve content references.</summary>
public interface IUriContext
{
    /// <summary>Gets or sets the base URI for relative references.</summary>
#nullable disable annotations
    Uri BaseUri { get; set; }
#nullable restore annotations
}
