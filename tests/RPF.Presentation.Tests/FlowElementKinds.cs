// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Names the kinds of elements that a random document holds besides its text blocks.</summary>
[Flags]
public enum FlowElementKinds
{
    /// <summary>No element is held by the document.</summary>
    None = 0,

    /// <summary>Figures anchored in paragraphs are held by the document.</summary>
    Figures = 1,

    /// <summary>Block containers with a user interface element are held by the document.</summary>
    BlockContainers = 2,

    /// <summary>Inline containers with a user interface element are held by the document.</summary>
    InlineContainers = 4,

    /// <summary>Every kind of element is held by the document.</summary>
    All = Figures | BlockContainers | InlineContainers,
}
