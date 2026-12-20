// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ContentPresenter.cs.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Content-source, access-key, template choice and change hooks of <see cref="ContentPresenter"/>.</summary>
public partial class ContentPresenter
{
    /// <summary>Identifies the property that names the template-owner property supplying content.</summary>
    public static readonly DependencyProperty ContentSourceProperty = DependencyProperty.Register(
        nameof(ContentSource),
        typeof(string),
        typeof(ContentPresenter),
        new FrameworkPropertyMetadata(ContentSourceContent));

    /// <summary>Identifies the property that presents underscores in string content as access keys.</summary>
    public static readonly DependencyProperty RecognizesAccessKeyProperty = DependencyProperty.Register(
        nameof(RecognizesAccessKey),
        typeof(bool),
        typeof(ContentPresenter),
        new FrameworkPropertyMetadata(false));

    /// <summary>Gets or sets the name of the template-owner property that supplies content.</summary>
    public string ContentSource
    {
        get => GetValue(ContentSourceProperty) as string;
        set => SetValue(ContentSourceProperty, value);
    }

    /// <summary>Gets or sets whether an underscore in string content marks an access key.</summary>
    public bool RecognizesAccessKey
    {
        get => (bool)GetValue(RecognizesAccessKeyProperty);
        set => SetValue(RecognizesAccessKeyProperty, value);
    }

    /// <summary>Gets whether the content template selector needs to be serialized; WPF never serializes it for a presenter.</summary>
    /// <returns>Always <see langword="false"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeContentTemplateSelector() => false;

    /// <summary>Chooses the template that presents the current content.</summary>
    /// <returns>The content template, the selected template, a data template found for the type of the content, or a built-in template.</returns>
    protected virtual DataTemplate ChooseTemplate()
    {
        var content = Content;
        var template = ContentTemplate;
        if (template is null && ContentTemplateSelector is { } selector)
        {
            template = selector.SelectTemplate(content, this);
        }

        return template ?? SelectDefaultTemplate(content);
    }

    /// <summary>Responds after the content template changes; the chosen template is released so that it is chosen again.</summary>
    /// <param name="oldContentTemplate">The previous template.</param>
    /// <param name="newContentTemplate">The new template.</param>
    protected virtual void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate) => ReleaseChosenTemplate();

    /// <summary>Responds after the content template selector changes; the chosen template is released so that it is chosen again.</summary>
    /// <param name="oldContentTemplateSelector">The previous selector.</param>
    /// <param name="newContentTemplateSelector">The new selector.</param>
    protected virtual void OnContentTemplateSelectorChanged(DataTemplateSelector oldContentTemplateSelector, DataTemplateSelector newContentTemplateSelector) =>
        ReleaseChosenTemplate();

    /// <summary>Responds after the content string format changes.</summary>
    /// <param name="oldContentStringFormat">The previous format.</param>
    /// <param name="newContentStringFormat">The new format.</param>
    protected virtual void OnContentStringFormatChanged(string oldContentStringFormat, string newContentStringFormat)
    {
    }

    /// <summary>Responds after the template that presents the content changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected virtual void OnTemplateChanged(DataTemplate oldTemplate, DataTemplate newTemplate)
    {
    }

    /// <summary>Calls the template hook of a presenter after its content template changed.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change.</param>
    private static void OnContentTemplateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ContentPresenter)d).OnContentTemplateChanged((DataTemplate)e.OldValue, (DataTemplate)e.NewValue);

    /// <summary>Calls the selector hook of a presenter after its content template selector changed.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change.</param>
    private static void OnContentTemplateSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ContentPresenter)d).OnContentTemplateSelectorChanged((DataTemplateSelector)e.OldValue, (DataTemplateSelector)e.NewValue);

    /// <summary>Calls the string format hook of a presenter after its content string format changed.</summary>
    /// <param name="d">The presenter.</param>
    /// <param name="e">The change.</param>
    private static void OnContentStringFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ContentPresenter)d).OnContentStringFormatChanged((string)e.OldValue, (string)e.NewValue);
}
