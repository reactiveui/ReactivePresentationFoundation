// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Allows a shared dispatcher-associated definition to publish immutable state.</summary>
internal interface ISealable
{
    /// <summary>Gets whether this instance can publish immutable state.</summary>
    bool CanSeal { get; }

    /// <summary>Gets whether this instance has published immutable state.</summary>
    bool IsSealed { get; }

    /// <summary>Seals this instance and detaches its dispatcher ownership.</summary>
    void Seal();
}
