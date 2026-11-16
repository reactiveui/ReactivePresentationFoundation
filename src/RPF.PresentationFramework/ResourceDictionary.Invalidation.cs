// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows;

/// <summary>Stores the implicit data template invalidation flag.</summary>
public partial class ResourceDictionary
{
    /// <summary>Gets or sets a value indicating whether changes to this dictionary invalidate implicit data template lookups.</summary>
    [DefaultValue(false)]
    public bool InvalidatesImplicitDataTemplateResources { get; set; }
}
