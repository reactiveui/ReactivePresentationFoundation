// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides content presenter behavior.</summary>
public class ContentPresenter : ContentControl
{
    /// <summary>Performs the set template owner operation.</summary>
    /// <param name = "owner">The owner value.</param>
    internal void SetTemplateOwner(Control owner)
    {
        FontSize = owner.FontSize;
        Foreground = owner.Foreground;
        if (Content is not null || owner is not ContentControl content)
        {
            return;
        }

        Content = content.Content;
    }
}
