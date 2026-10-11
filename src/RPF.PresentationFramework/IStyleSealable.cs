// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Seals one definition in source traversal order.</summary>
internal interface IStyleSealable
{
    /// <summary>Seals the definition and its owned children without rolling back completed work.</summary>
    /// <param name="context">The sequential sealing operation.</param>
    void Seal(StyleSealContext context);
}
