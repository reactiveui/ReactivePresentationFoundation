// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace HeaderedTemplateVisualSample;

/// <summary>The template-selection states represented by the sample.</summary>
public enum QueueState
{
    /// <summary>The work needs immediate attention.</summary>
    Critical,

    /// <summary>The work is progressing normally.</summary>
    Routine,

    /// <summary>The work is complete.</summary>
    Completed,
}
