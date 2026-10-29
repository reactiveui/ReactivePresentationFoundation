// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exposes a base-typed property backed by a derived object.</summary>
public sealed class GetObjectDeclaredTypeHolder
{
    /// <summary>Gets the existing instance.</summary>
    public GetObjectDeclaredTypeBase Value { get; } = new GetObjectDeclaredTypeDerived();
}
