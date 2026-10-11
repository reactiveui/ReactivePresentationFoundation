// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Content-presence state and template change hooks of <see cref="ContentControl"/>.</summary>
public partial class ContentControl
{
    /// <summary>Identifies the content-presence property.</summary>
    public static readonly DependencyProperty HasContentProperty = RegisterHasContent();

    /// <summary>Identifies the key of the read-only content-presence property.</summary>
    private static DependencyPropertyKey _hasContentPropertyKey;

    /// <summary>Initializes static members of the <see cref="ContentControl"/> class: the type is the default style key, as in WPF.</summary>
    static ContentControl() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ContentControl), new FrameworkPropertyMetadata(typeof(ContentControl)));

    /// <summary>Gets whether the control has content.</summary>
    public bool HasContent => (bool)GetValue(HasContentProperty);

    /// <summary>Responds after the content template changes.</summary>
    /// <param name="oldContentTemplate">The previous template.</param>
    /// <param name="newContentTemplate">The new template.</param>
    protected virtual void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
    }

    /// <summary>Responds after the content string format changes.</summary>
    /// <param name="oldContentStringFormat">The previous format.</param>
    /// <param name="newContentStringFormat">The new format.</param>
    protected virtual void OnContentStringFormatChanged(string oldContentStringFormat, string newContentStringFormat)
    {
    }

    /// <summary>Registers the read-only content-presence property.</summary>
    /// <returns>The public property identifier.</returns>
    private static DependencyProperty RegisterHasContent()
    {
        _hasContentPropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasContent), typeof(bool), typeof(ContentControl), new(false));
        return _hasContentPropertyKey.DependencyProperty;
    }

    /// <summary>Publishes content presence and the template hooks after a property change.</summary>
    /// <param name="e">The property change.</param>
    private void NotifyContentParity(DependencyPropertyChangedEventArgs e)
    {
        if (e.Property == ContentProperty)
        {
            SetValue(_hasContentPropertyKey, e.NewValue is not null);
        }
        else if (e.Property == ContentTemplateProperty)
        {
            OnContentTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);
        }
        else if (e.Property == ContentStringFormatProperty)
        {
            OnContentStringFormatChanged((string)e.OldValue, (string)e.NewValue);
        }
    }
}
