// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Xaml.Compiler;

/// <summary>The result of inspecting one lexical binding resource scope.</summary>
internal enum BindingResourceClassification
{
    /// <summary>No declaration or opaque source was encountered.</summary>
    NotFound,

    /// <summary>The key names a canonical CollectionViewSource.</summary>
    CollectionViewSource,

    /// <summary>The key names another resource type.</summary>
    Other,

    /// <summary>A nearer external or merged dictionary may define the key.</summary>
    Opaque,
}
