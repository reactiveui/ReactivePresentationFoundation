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

    /// <summary>Stores whether the font follows the owner.</summary>
    private bool _usesOwnerFont;

    /// <summary>Stores whether the foreground follows the owner.</summary>
    private bool _usesOwnerForeground;

    /// <summary>Initializes the nonfocusable content presentation default.</summary>
    static ContentPresenter() => FocusableProperty.OverrideMetadata(typeof(ContentPresenter), new FrameworkPropertyMetadata(false));

    /// <summary>Applies content and appearance from the template owner.</summary>
    /// <param name="owner">The template owner.</param>
    internal void SetTemplateOwner(Control owner)
    {
        if (!_ownerInitialized)
        {
            _usesOwnerContent = !HasLocalValue(ContentProperty) && !HasTemplateValue(ContentProperty);
            _usesOwnerFont = !HasLocalValue(FontSizeProperty) && !HasTemplateValue(FontSizeProperty);
            _usesOwnerForeground = !HasLocalValue(ForegroundProperty) && !HasTemplateValue(ForegroundProperty);
            _ownerInitialized = true;
        }

        ApplyOwnerAppearance(owner);

        if (!_usesOwnerContent || owner is not ContentControl content)
        {
            return;
        }

        SetTemplateValue(ContentProperty, content.Content);
        SetTemplateValue(ContentTemplateProperty, content.ContentTemplate);
    }

    /// <summary>Refreshes appearance delegated by the template to its owner.</summary>
    /// <param name="owner">The template owner.</param>
    private void ApplyOwnerAppearance(Control owner)
    {
        if (_usesOwnerFont)
        {
            SetTemplateValue(FontSizeProperty, owner.FontSize);
        }

        if (!_usesOwnerForeground)
        {
            return;
        }

        SetTemplateValue(ForegroundProperty, owner.Foreground);
    }
}
