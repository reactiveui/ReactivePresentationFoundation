// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary> Used by <c>System.Windows.Controls.ItemContainerGenerator</c> to indicate the status of its item generation. </summary>
public enum GeneratorStatus
{
    /// <summary> The generator has not tried to generate content. </summary>
    NotStarted = 0,

    /// <summary> The generator is generating containers. </summary>
    GeneratingContainers = 1,

    /// <summary> The generator has finished generating containers. </summary>
    ContainersGenerated = 2,

    /// <summary> The generator has finished generating containers, but encountered one or more errors. </summary>
    Error = 3,
}
