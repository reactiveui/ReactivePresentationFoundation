// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Stages structural immutability before running user value validators.</summary>
internal interface IStyleSealable
{
    /// <summary>Gets whether this definition is immutable.</summary>
    bool IsSealed { get; }

    /// <summary>Guards this definition and visits its owned definitions.</summary>
    /// <param name="context">The graph being sealed.</param>
    void PrepareSeal(StyleSealContext context);

    /// <summary>Validates the guarded definition.</summary>
    void ValidateSeal();

    /// <summary>Commits or abandons structural sealing.</summary>
    /// <param name="success">Whether every validation succeeded.</param>
    void FinishSeal(bool success);
}
