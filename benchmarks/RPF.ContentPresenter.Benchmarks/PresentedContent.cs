// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.ContentPresenter.Benchmarks;

/// <summary>The kinds of content a content presenter shows.</summary>
public enum PresentedContent
{
    /// <summary>A string shown in a text block.</summary>
    Text,

    /// <summary>An element shown as the child.</summary>
    Element,

    /// <summary>Data shown through a data template.</summary>
    Data,
}
