// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Presents content supplied directly or by a control template owner.</summary>
public partial class ContentPresenter : ContentControl
{
    /// <summary>Stores whether the content follows its template owner.</summary>
    private bool _usesOwnerContent;

    /// <summary>Stores whether owner selection has been initialized.</summary>
    private bool _ownerInitialized;

    /// <summary>Stores whether the font follows the owner.</summary>
    private bool _usesOwnerFont;

    /// <summary>Stores whether the foreground follows the owner.</summary>
    private bool _usesOwnerForeground;

    /// <summary>Fences appearance and content copies across genuine owner callbacks.</summary>
    private ulong _templateOwnerVersion;

    /// <summary>Initializes the nonfocusable content presentation default.</summary>
    static ContentPresenter()
    {
        // A content presenter is not a control in WPF and has no theme style; RPF's presenter derives from ContentControl, so it clears the key.
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ContentPresenter), new FrameworkPropertyMetadata((object?)null));
        FocusableProperty.OverrideMetadata(typeof(ContentPresenter), new FrameworkPropertyMetadata(false));
        HorizontalContentAlignmentProperty.OverrideMetadata(typeof(ContentPresenter), new FrameworkPropertyMetadata(HorizontalAlignment.Stretch, FrameworkPropertyMetadataOptions.None));
        VerticalContentAlignmentProperty.OverrideMetadata(typeof(ContentPresenter), new FrameworkPropertyMetadata(VerticalAlignment.Stretch, FrameworkPropertyMetadataOptions.None));
    }

    /// <summary>Gets that copied presentation never reassigns the outer owner's logical content.</summary>
    internal override bool OwnsLogicalContent => false;

    /// <inheritdoc/>
    internal override bool UsesContentDataContext => true;

    /// <summary>Gets whether this presenter shows the content of the control it presents for, which belongs to whoever supplied it to that control.</summary>
    internal bool PresentsOwnerContent => _usesOwnerContent;

    /// <summary>Applies content and appearance from the template owner.</summary>
    /// <param name="owner">The template owner.</param>
    internal void SetTemplateOwner(Control owner)
    {
        _templateOwnerVersion = unchecked(_templateOwnerVersion + 1);
        var version = _templateOwnerVersion;
        if (!_ownerInitialized)
        {
            _usesOwnerContent = !HasLocalValue(ContentProperty) && !HasTemplateValue(ContentProperty);
            _usesOwnerFont = !HasLocalValue(FontSizeProperty) && !HasTemplateValue(FontSizeProperty);
            _usesOwnerForeground = !HasLocalValue(ForegroundProperty) && !HasTemplateValue(ForegroundProperty);
            _ownerInitialized = true;
        }

        if (!ApplyOwnerAppearance(owner, version) || !_usesOwnerContent || ReadOwnerContent(owner, ContentSource) is not { } ownerContent)
        {
            return;
        }

        ApplyOwnerContent(ownerContent, owner, version);
    }

    /// <summary>Copies the content contract while the owner request remains current.</summary>
    /// <param name="content">The content the owner supplies for the content source of this presenter.</param>
    /// <param name="owner">The template owner.</param>
    /// <param name="version">The captured owner revision.</param>
    private void ApplyOwnerContent(OwnerContent content, Control owner, ulong version)
    {
        SetTemplateValue(ContentProperty, content.Content);
        if (!IsCurrentOwner(owner, version))
        {
            return;
        }

        SetTemplateValue(ContentTemplateProperty, content.Template);
        if (!IsCurrentOwner(owner, version))
        {
            return;
        }

        SetTemplateValue(ContentTemplateSelectorProperty, content.TemplateSelector);
        if (!IsCurrentOwner(owner, version))
        {
            return;
        }

        SetTemplateValue(ContentStringFormatProperty, content.StringFormat);
    }

    /// <summary>Refreshes appearance delegated by the template to its owner.</summary>
    /// <param name="owner">The template owner.</param>
    /// <param name="version">The current copy request revision.</param>
    /// <returns>Whether callbacks preserved the owner and request.</returns>
    private bool ApplyOwnerAppearance(Control owner, ulong version)
    {
        if (_usesOwnerFont)
        {
            SetTemplateValue(FontSizeProperty, owner.FontSize);
            if (!IsCurrentOwner(owner, version))
            {
                return false;
            }
        }

        if (_usesOwnerForeground)
        {
            SetTemplateValue(ForegroundProperty, owner.Foreground);
        }

        return IsCurrentOwner(owner, version);
    }

    /// <summary>Checks the actual templated parent and the latest copy revision.</summary>
    /// <param name="owner">The captured template owner.</param>
    /// <param name="version">The captured copy revision.</param>
    /// <returns>Whether this copy still owns its continuation.</returns>
    private bool IsCurrentOwner(Control owner, ulong version) =>
        version == _templateOwnerVersion && ReferenceEquals(RawTemplatedParent, owner);
}
