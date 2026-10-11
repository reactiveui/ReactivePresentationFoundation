// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Presents content supplied directly or by a control template owner.</summary>
public class ContentPresenter : ContentControl
{
    /// <summary>Stores whether the content follows its template owner.</summary>
    private bool _usesOwnerContent;

    /// <summary>Stores whether owner selection has been initialized.</summary>
    private bool _ownerInitialized;

    /// <summary>Applies content and appearance from the template owner.</summary>
    /// <param name="owner">The template owner.</param>
    internal void SetTemplateOwner(Control owner)
    {
        FontSize = owner.FontSize;
        Foreground = owner.Foreground;
        if (!_ownerInitialized)
        {
            _usesOwnerContent = !HasLocalValue(ContentProperty);
            _ownerInitialized = true;
        }

        if (!_usesOwnerContent || owner is not ContentControl content)
        {
            return;
        }

        Content = content.Content;
        ContentTemplate = content.ContentTemplate;
    }
}
