// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml.Schema;

/// <summary>Specifies the result of a member's serialization query.</summary>
public enum ShouldSerializeResult
{
    /// <summary>No explicit serialization decision was supplied.</summary>
    Default,
    /// <summary>The member should be serialized.</summary>
    True,
    /// <summary>The member should not be serialized.</summary>
    False,
}
