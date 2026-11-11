// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Content-source, access-key and template selection members of <see cref="ContentPresenter"/>.</summary>
public partial class ContentPresenter
{
    /// <summary>Identifies the property that names the template-owner property supplying content.</summary>
    public static readonly DependencyProperty ContentSourceProperty = DependencyProperty.Register(
        nameof(ContentSource),
        typeof(string),
        typeof(ContentPresenter),
        new("Content"));

    /// <summary>Identifies the property that converts underscores in text content to access keys.</summary>
    public static readonly DependencyProperty RecognizesAccessKeyProperty = DependencyProperty.Register(
        nameof(RecognizesAccessKey),
        typeof(bool),
        typeof(ContentPresenter),
        new(false));

    /// <summary>Gets or sets the name of the template-owner property that supplies content.</summary>
    public string ContentSource
    {
        get => (string)GetValue(ContentSourceProperty);
        set => SetValue(ContentSourceProperty, value);
    }

    /// <summary>Gets or sets whether underscores in text content mark access keys.</summary>
    public bool RecognizesAccessKey
    {
        get => (bool)GetValue(RecognizesAccessKeyProperty);
        set => SetValue(RecognizesAccessKeyProperty, value);
    }

    /// <summary>Gets whether the content template selector needs to be serialized.</summary>
    /// <returns><see langword="true"/> when a selector is set and no template overrides it.</returns>
    public bool ShouldSerializeContentTemplateSelector() => ContentTemplateSelector is not null && ContentTemplate is null;

    /// <summary>Chooses the template that presents the current content.</summary>
    /// <returns>The explicit, selected or type-keyed template, or null for built-in presentation.</returns>
    protected virtual DataTemplate ChooseTemplate()
    {
        var content = Content;
        var template = ContentTemplate ?? ContentTemplateSelector?.SelectTemplate(content, this);
        if (template is not null || content is null || content is UIElement)
        {
            return template;
        }

        var dataType = content.GetType();
        return (dataType != typeof(object) ? TryFindResource(new DataTemplateKey(dataType)) as DataTemplate : null)
            ?? TryFindResource(dataType) as DataTemplate;
    }

    /// <summary>Responds after the template that presents the content changes.</summary>
    /// <param name="oldTemplate">The previous template.</param>
    /// <param name="newTemplate">The new template.</param>
    protected virtual void OnTemplateChanged(DataTemplate oldTemplate, DataTemplate newTemplate)
    {
    }

    /// <inheritdoc/>
    protected override void OnContentTemplateChanged(DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);
        OnTemplateChanged(oldContentTemplate, newContentTemplate);
    }
}
