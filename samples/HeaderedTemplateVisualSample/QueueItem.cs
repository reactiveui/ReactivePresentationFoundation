// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace HeaderedTemplateVisualSample;

/// <summary>A build-queue item presented by state-specific reusable controls.</summary>
/// <param name="Title">The work title.</param>
/// <param name="Owner">The current owner.</param>
/// <param name="Progress">The completion percentage.</param>
/// <param name="State">The presentation state.</param>
public sealed record QueueItem(string Title, string Owner, double Progress, QueueState State);
