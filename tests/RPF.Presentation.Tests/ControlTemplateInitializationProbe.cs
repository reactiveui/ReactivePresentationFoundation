// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Records the owner observed by a XAML-created template element.</summary>
public sealed class ControlTemplateInitializationProbe : Border
{
    /// <summary>Gets the owner observed when initialization completed.</summary>
    public DependencyObject? OwnerAtInitialization { get; private set; }

    /// <inheritdoc/>
    protected override void OnInitialized(EventArgs e)
    {
        OwnerAtInitialization = TemplatedParent;
        base.OnInitialized(e);
    }
}
