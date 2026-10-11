// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides a named framework element through the supported input contract.</summary>
/// <remarks>The inherited input contract retains its existing mouse and stylus limitations.</remarks>
public interface IFrameworkInputElement : IInputElement
{
    /// <summary>Gets or sets the element's name in its framework namescope.</summary>
    string Name { get; set; }
}
