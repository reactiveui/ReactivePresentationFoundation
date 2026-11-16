// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Names the steps of a composition that an editor shows.</summary>
internal enum ImeCompositionStep
{
    /// <summary>The composition starts and its text replaces the selection.</summary>
    Start = 0,

    /// <summary>The composition text changes.</summary>
    Update = 1,

    /// <summary>The composition completes and its result replaces the composition text.</summary>
    Complete = 2,
}
